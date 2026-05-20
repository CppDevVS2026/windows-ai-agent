"""Planner — breaks user requests into actionable steps."""

from __future__ import annotations

import json
import logging

from agent.backends.base import LLMBase
from agent.core.prompts import PLANNING_PROMPT, SYSTEM_PROMPT

logger = logging.getLogger(__name__)


class Planner:
    """Takes a user request and creates an execution plan."""

    def __init__(self, llm: LLMBase):
        self.llm = llm

    async def create_plan(self, task: str, context: str = "") -> list[str]:
        """Generate a plan for the given task."""
        messages = [
            {"role": "system", "content": SYSTEM_PROMPT},
            {"role": "user", "content": PLANNING_PROMPT.format(task=task)},
        ]

        if context:
            messages.insert(1, {"role": "system", "content": f"Current context:\n{context}"})

        response = await self.llm.generate(messages, temperature=0.3, max_tokens=1024)

        try:
            parsed = self._parse_json_response(response.content)
            if parsed.get("action") == "PLAN":
                steps = parsed.get("arguments", {}).get("steps", [])
                if steps:
                    return steps
        except (json.JSONDecodeError, KeyError):
            pass

        # Fallback: extract steps from plain text
        return self._extract_steps_fallback(response.content, task)

    def _parse_json_response(self, content: str) -> dict:
        """Parse JSON from LLM response, handling markdown code blocks."""
        content = content.strip()
        if content.startswith("```"):
            lines = content.split("\n")
            content = "\n".join(lines[1:-1]) if lines[-1].strip() == "```" else "\n".join(lines[1:])
        return json.loads(content)

    def _extract_steps_fallback(self, content: str, task: str) -> list[str]:
        """Extract steps from non-JSON response."""
        lines = content.strip().split("\n")
        steps = []
        for line in lines:
            line = line.strip()
            if line and (line[0].isdigit() or line.startswith("-") or line.startswith("*")):
                cleaned = line.lstrip("0123456789.-*) ").strip()
                if cleaned:
                    steps.append(cleaned)

        if not steps:
            steps = [f"Execute: {task}"]

        return steps
