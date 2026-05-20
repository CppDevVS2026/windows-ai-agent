"""Configuration management for the AI Agent."""

from __future__ import annotations

import os
from enum import Enum
from pathlib import Path

from pydantic import Field
from pydantic_settings import BaseSettings


class LLMBackend(str, Enum):
    OLLAMA = "ollama"
    HUGGINGFACE = "huggingface"
    OPENAI = "openai"


class MCPTransport(str, Enum):
    STDIO = "stdio"
    SSE = "sse"
    HTTP = "http"


class TypingSpeed(str, Enum):
    INSTANT = "instant"
    HUMAN = "human"
    SLOW = "slow"


class AgentConfig(BaseSettings):
    """All agent configuration, loaded from env vars or .env file."""

    model_config = {"env_prefix": "AI_AGENT_", "env_file": ".env", "extra": "ignore"}

    # LLM Backend
    backend: LLMBackend = Field(default=LLMBackend.OLLAMA, alias="AI_AGENT_BACKEND")

    # Ollama settings
    ollama_model: str = Field(default="llama3.1", alias="OLLAMA_MODEL")
    ollama_url: str = Field(default="http://localhost:11434", alias="OLLAMA_URL")

    # HuggingFace settings
    hf_api_token: str = Field(default="", alias="HF_API_TOKEN")
    hf_model: str = Field(default="meta-llama/Llama-3.1-8B-Instruct", alias="HF_MODEL")

    # OpenAI settings
    openai_api_key: str = Field(default="", alias="OPENAI_API_KEY")
    openai_model: str = Field(default="gpt-4o", alias="OPENAI_MODEL")

    # MCP settings
    mcp_transport: MCPTransport = Field(default=MCPTransport.STDIO, alias="MCP_TRANSPORT")
    mcp_server_url: str = Field(default="http://localhost:8080", alias="MCP_SERVER_URL")
    mcp_server_command: str = Field(default="uvx windows-mcp", alias="MCP_SERVER_COMMAND")

    # Agent behavior
    typing_speed: TypingSpeed = Field(default=TypingSpeed.HUMAN, alias="AI_AGENT_TYPING_SPEED")
    verbose: bool = Field(default=True, alias="AI_AGENT_VERBOSE")
    memory_file: str = Field(default="~/.ai_agent_memory.json", alias="AI_AGENT_MEMORY_FILE")
    max_retries: int = Field(default=3, alias="AI_AGENT_MAX_RETRIES")
    max_steps: int = Field(default=20, alias="AI_AGENT_MAX_STEPS")
    screenshot_after_action: bool = Field(default=True, alias="AI_AGENT_SCREENSHOT_AFTER_ACTION")

    @property
    def memory_path(self) -> Path:
        return Path(os.path.expanduser(self.memory_file))


def load_config() -> AgentConfig:
    """Load configuration from environment and .env file."""
    return AgentConfig()
