"""Persistent memory store for the AI agent."""

from __future__ import annotations

import json
import logging
import time
from pathlib import Path
from typing import Any

logger = logging.getLogger(__name__)

MAX_INTERACTIONS = 100
MAX_CONTEXT_ITEMS = 5


class MemoryStore:
    """Persistent memory that stores past interactions and learned preferences."""

    def __init__(self, path: Path):
        self.path = path
        self.interactions: list[dict[str, Any]] = []
        self.preferences: dict[str, Any] = {}
        self.shortcuts: dict[str, str] = {}
        self._loaded = False

    async def load(self):
        """Load memory from disk."""
        if self.path.exists():
            try:
                data = json.loads(self.path.read_text(encoding="utf-8"))
                self.interactions = data.get("interactions", [])
                self.preferences = data.get("preferences", {})
                self.shortcuts = data.get("shortcuts", {})
                self._loaded = True
                logger.info(f"Loaded {len(self.interactions)} past interactions from memory")
            except (json.JSONDecodeError, OSError) as e:
                logger.warning(f"Could not load memory: {e}")
        else:
            self._loaded = True

    async def save(self):
        """Save memory to disk."""
        try:
            self.path.parent.mkdir(parents=True, exist_ok=True)
            data = {
                "interactions": self.interactions[-MAX_INTERACTIONS:],
                "preferences": self.preferences,
                "shortcuts": self.shortcuts,
            }
            self.path.write_text(json.dumps(data, indent=2), encoding="utf-8")
        except OSError as e:
            logger.warning(f"Could not save memory: {e}")

    async def save_interaction(
        self,
        task: str,
        actions: list[dict[str, Any]],
        success: bool,
    ):
        """Record a completed interaction."""
        self.interactions.append(
            {
                "task": task,
                "actions_count": len(actions),
                "success": success,
                "timestamp": time.time(),
                "summary": self._summarize_actions(actions),
            }
        )

        # Trim old interactions
        if len(self.interactions) > MAX_INTERACTIONS:
            self.interactions = self.interactions[-MAX_INTERACTIONS:]

        await self.save()

    async def get_relevant_context(self, task: str) -> str:
        """Get relevant context from memory for the current task."""
        if not self.interactions:
            return ""

        # Find similar past tasks (simple keyword matching)
        task_words = set(task.lower().split())
        scored: list[tuple[float, dict]] = []

        for interaction in self.interactions:
            past_words = set(interaction["task"].lower().split())
            overlap = len(task_words & past_words)
            if overlap > 0:
                score = overlap / max(len(task_words), 1)
                scored.append((score, interaction))

        scored.sort(key=lambda x: x[0], reverse=True)
        relevant = scored[:MAX_CONTEXT_ITEMS]

        if not relevant:
            return ""

        context_parts = ["Relevant past interactions:"]
        for score, interaction in relevant:
            status = "succeeded" if interaction["success"] else "failed"
            context_parts.append(
                f'- "{interaction["task"]}" ({status}, {interaction["actions_count"]} actions)'
            )

        return "\n".join(context_parts)

    def _summarize_actions(self, actions: list[dict[str, Any]]) -> str:
        """Create a brief summary of actions taken."""
        if not actions:
            return "No actions"
        action_names = [a.get("action", "unknown") for a in actions[:5]]
        return " -> ".join(action_names)

    def set_preference(self, key: str, value: Any):
        """Store a user preference."""
        self.preferences[key] = value

    def get_preference(self, key: str, default: Any = None) -> Any:
        """Retrieve a user preference."""
        return self.preferences.get(key, default)

    def add_shortcut(self, name: str, task: str):
        """Add a named shortcut for a common task."""
        self.shortcuts[name] = task

    def get_shortcut(self, name: str) -> str | None:
        """Look up a task shortcut."""
        return self.shortcuts.get(name)
