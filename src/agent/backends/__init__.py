"""LLM Backend implementations."""

from agent.backends.base import LLMBase, LLMResponse
from agent.backends.huggingface import HuggingFaceBackend
from agent.backends.ollama import OllamaBackend
from agent.backends.openai import OpenAIBackend
from agent.config import AgentConfig, LLMBackend

__all__ = [
    "LLMBase",
    "LLMResponse",
    "OllamaBackend",
    "HuggingFaceBackend",
    "OpenAIBackend",
    "create_backend",
]


def create_backend(config: AgentConfig) -> LLMBase:
    """Factory to create the appropriate LLM backend from config."""
    if config.backend == LLMBackend.OLLAMA:
        return OllamaBackend(model=config.ollama_model, base_url=config.ollama_url)
    elif config.backend == LLMBackend.HUGGINGFACE:
        return HuggingFaceBackend(model=config.hf_model, api_token=config.hf_api_token)
    elif config.backend == LLMBackend.OPENAI:
        return OpenAIBackend(model=config.openai_model, api_key=config.openai_api_key)
    else:
        raise ValueError(f"Unknown backend: {config.backend}")
