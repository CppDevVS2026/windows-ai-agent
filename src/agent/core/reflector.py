"""Reflector — evaluates results and decides whether to continue, retry, or adapt."""

from __future__ import annotations

import json
import logging
from dataclasses import dataclass

from agent.backends.base import LLMBase
from agent.core.prompts import REFLECTION_PROMPT, SYSTEM_PROMPT

logger = logging.getLogger(__name__)


@dataclass
class Reflection:
    """Result of reflecting on an action's outcome."""

    should_continue: bool
    should_retry: bool
    reasoning: str
    next_step_hint: str = ""
    confidence: float = 0.8


class Reflector:
    """Evaluates action results and decides the next course of action."""

    def __init__(self, llm: LLMBase):
        self.llm = llm

    async def reflect(
        self,
        task: str,
        plan: list[str],
        current_step: int,
        last_action: str,
        result: str,
    ) -> Reflection:
        """Reflect on the last action's result and decide what to do next."""
        prompt = REFLECTION_PROMPT.format(
            task=task,
            plan="\n".join(f"  {i + 1}. {s}" for i, s in enumerate(plan)),
            current_step=plan[current_step] if current_step < len(plan) else "N/A",
            last_action=last_action,
            result=result[:500],
            steps_completed=current_step,
            total_steps=len(plan),
        )

        messages = [
            {"role": "system", "content": SYSTEM_PROMPT},
            {"role": "user", "content": prompt},
        ]

        response = await self.llm.generate(messages, temperature=0.2, max_tokens=512)

        return self._parse_reflection(response.content)

    def _parse_reflection(self, content: str) -> Reflection:
        """Parse reflection from LLM response."""
        try:
            # Try to parse as JSON action
            content_stripped = content.strip()
            brace_start = content_stripped.find("{")
            brace_end = content_stripped.rfind("}")
            if brace_start != -1 and brace_end != -1:
                json_str = content_stripped[brace_start : brace_end + 1]
                data = json.loads(json_str)

                action = data.get("action", "")
                thinking = data.get("thinking", "")

                if action == "DONE":
                    return Reflection(
                        should_continue=False,
                        should_retry=False,
                        reasoning=thinking,
                        confidence=0.9,
                    )

                return Reflection(
                    should_continue=True,
                    should_retry=False,
                    reasoning=thinking,
                    next_step_hint=data.get("explanation", ""),
                    confidence=0.8,
                )
        except (json.JSONDecodeError, KeyError):
            pass

        # Fallback: assume we should continue
        should_retry = any(
            word in content.lower() for word in ["retry", "try again", "failed", "error"]
        )

        return Reflection(
            should_continue=True,
            should_retry=should_retry,
            reasoning=content[:200],
            confidence=0.6,
        )
