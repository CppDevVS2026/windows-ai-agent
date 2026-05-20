"""Hugging Face Inference API backend — free tier available."""

from __future__ import annotations

import httpx

from agent.backends.base import LLMBase, LLMResponse


class HuggingFaceBackend(LLMBase):
    """Uses Hugging Face's free Inference API for LLM generation."""

    API_URL = "https://api-inference.huggingface.co/models"

    def __init__(
        self,
        model: str = "meta-llama/Llama-3.1-8B-Instruct",
        api_token: str = "",
    ):
        self.model = model
        self.api_token = api_token

    @property
    def name(self) -> str:
        return f"HuggingFace ({self.model.split('/')[-1]})"

    def _headers(self) -> dict[str, str]:
        headers = {"Content-Type": "application/json"}
        if self.api_token:
            headers["Authorization"] = f"Bearer {self.api_token}"
        return headers

    async def is_available(self) -> bool:
        try:
            async with httpx.AsyncClient(timeout=10.0) as client:
                resp = await client.get(
                    f"{self.API_URL}/{self.model}",
                    headers=self._headers(),
                )
                return resp.status_code == 200
        except (httpx.ConnectError, httpx.TimeoutException):
            return False

    def _format_messages(self, messages: list[dict[str, str]]) -> str:
        """Format chat messages into a prompt string for the model."""
        parts = []
        for msg in messages:
            role = msg["role"]
            content = msg["content"]
            if role == "system":
                parts.append(f"<|system|>\n{content}</s>")
            elif role == "user":
                parts.append(f"<|user|>\n{content}</s>")
            elif role == "assistant":
                parts.append(f"<|assistant|>\n{content}</s>")
        parts.append("<|assistant|>\n")
        return "\n".join(parts)

    async def generate(
        self,
        messages: list[dict[str, str]],
        temperature: float = 0.7,
        max_tokens: int = 2048,
    ) -> LLMResponse:
        prompt = self._format_messages(messages)

        payload = {
            "inputs": prompt,
            "parameters": {
                "temperature": temperature,
                "max_new_tokens": max_tokens,
                "return_full_text": False,
            },
        }

        async with httpx.AsyncClient(timeout=120.0) as client:
            resp = await client.post(
                f"{self.API_URL}/{self.model}",
                json=payload,
                headers=self._headers(),
            )
            resp.raise_for_status()
            data = resp.json()

        if isinstance(data, list) and len(data) > 0:
            content = data[0].get("generated_text", "")
        else:
            content = str(data)

        return LLMResponse(
            content=content,
            model=self.model,
            tokens_used=0,
            finish_reason="stop",
            raw=data if isinstance(data, dict) else {"response": data},
        )
