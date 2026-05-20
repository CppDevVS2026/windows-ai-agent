"""Base class for LLM backends."""

from __future__ import annotations

from abc import ABC, abstractmethod
from dataclasses import dataclass, field


@dataclass
class LLMResponse:
    """Response from an LLM call."""

    content: str
    model: str
    tokens_used: int = 0
    finish_reason: str = "stop"
    raw: dict = field(default_factory=dict)


class LLMBase(ABC):
    """Abstract base class for LLM backends."""

    @abstractmethod
    async def generate(
        self,
        messages: list[dict[str, str]],
        temperature: float = 0.7,
        max_tokens: int = 2048,
    ) -> LLMResponse:
        """Generate a response from the LLM."""
        ...

    @abstractmethod
    async def is_available(self) -> bool:
        """Check if the backend is reachable and functional."""
        ...

    @property
    @abstractmethod
    def name(self) -> str:
        """Human-readable name of the backend."""
        ...
