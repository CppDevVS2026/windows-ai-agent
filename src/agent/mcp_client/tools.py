"""High-level wrappers around Windows-MCP tools for the agent to use."""

from __future__ import annotations

import asyncio
import random
from typing import Any

from agent.config import AgentConfig, TypingSpeed
from agent.mcp_client.client import MCPClient


class WindowsTools:
    """Provides human-like wrappers around Windows-MCP tools.

    Adds natural delays, retries, and verification to make interactions
    feel more human-like rather than instant bot actions.
    """

    def __init__(self, client: MCPClient, config: AgentConfig):
        self.client = client
        self.config = config

    def _typing_delay(self) -> float:
        """Get delay between keystrokes based on typing speed setting."""
        if self.config.typing_speed == TypingSpeed.INSTANT:
            return 0.0
        elif self.config.typing_speed == TypingSpeed.HUMAN:
            return random.uniform(0.03, 0.08)
        else:  # SLOW
            return random.uniform(0.08, 0.15)

    async def _humanize_delay(self, min_ms: int = 200, max_ms: int = 800):
        """Add a natural human-like delay before an action."""
        if self.config.typing_speed == TypingSpeed.INSTANT:
            return
        delay = random.uniform(min_ms / 1000, max_ms / 1000)
        await asyncio.sleep(delay)

    async def open_app(self, app_name: str) -> dict[str, Any]:
        """Open an application by name."""
        await self._humanize_delay(300, 600)
        return await self.client.call_tool("App", {"app_name": app_name})

    async def shell(self, command: str, timeout: int = 30) -> dict[str, Any]:
        """Execute a PowerShell command."""
        await self._humanize_delay(100, 300)
        return await self.client.call_tool(
            "Shell",
            {
                "command": command,
                "timeout": timeout,
            },
        )

    async def screenshot(self) -> dict[str, Any]:
        """Take a screenshot of the current screen."""
        return await self.client.call_tool("Screenshot", {})

    async def snapshot(self, app_name: str = "", use_dom: bool = False) -> dict[str, Any]:
        """Get the UI state/accessibility tree."""
        return await self.client.call_tool(
            "Snapshot",
            {
                "app_name": app_name,
                "use_dom": use_dom,
            },
        )

    async def click(
        self,
        element_id: int | None = None,
        x: int | None = None,
        y: int | None = None,
        click_type: str = "single",
        button: str = "left",
    ) -> dict[str, Any]:
        """Click on an element or coordinate."""
        await self._humanize_delay(150, 400)
        args: dict[str, Any] = {"click_type": click_type, "button": button}
        if element_id is not None:
            args["element_id"] = element_id
        if x is not None and y is not None:
            args["x"] = x
            args["y"] = y
        return await self.client.call_tool("Click", args)

    async def type_text(self, text: str, element_id: int | None = None) -> dict[str, Any]:
        """Type text, optionally into a specific element."""
        await self._humanize_delay(200, 500)
        args: dict[str, Any] = {"text": text}
        if element_id is not None:
            args["element_id"] = element_id
        return await self.client.call_tool("Type", args)

    async def scroll(
        self,
        direction: str = "down",
        amount: int = 3,
        element_id: int | None = None,
    ) -> dict[str, Any]:
        """Scroll in a direction."""
        await self._humanize_delay(100, 300)
        args: dict[str, Any] = {"direction": direction, "amount": amount}
        if element_id is not None:
            args["element_id"] = element_id
        return await self.client.call_tool("Scroll", args)

    async def move(self, x: int, y: int) -> dict[str, Any]:
        """Move the mouse to a position."""
        await self._humanize_delay(100, 200)
        return await self.client.call_tool("Move", {"x": x, "y": y})

    async def shortcut(self, keys: str) -> dict[str, Any]:
        """Press a keyboard shortcut (e.g., 'ctrl+c', 'alt+tab')."""
        await self._humanize_delay(100, 300)
        return await self.client.call_tool("Shortcut", {"keys": keys})

    async def wait(self, seconds: float = 1.0) -> dict[str, Any]:
        """Wait for a specified time."""
        return await self.client.call_tool("Wait", {"seconds": seconds})

    async def clipboard(self, action: str = "get", text: str = "") -> dict[str, Any]:
        """Get or set clipboard content."""
        args: dict[str, Any] = {"action": action}
        if text:
            args["text"] = text
        return await self.client.call_tool("Clipboard", args)

    async def notification(self, title: str, message: str) -> dict[str, Any]:
        """Show a Windows notification."""
        return await self.client.call_tool(
            "Notification",
            {
                "title": title,
                "message": message,
            },
        )

    async def scrape(self, url: str = "") -> dict[str, Any]:
        """Scrape web page content from the active browser."""
        args: dict[str, Any] = {}
        if url:
            args["url"] = url
        return await self.client.call_tool("Scrape", args)

    async def process(self, action: str = "list", name: str = "") -> dict[str, Any]:
        """Manage processes — list, kill, etc."""
        args: dict[str, Any] = {"action": action}
        if name:
            args["name"] = name
        return await self.client.call_tool("Process", args)

    async def filesystem(self, action: str, path: str = "", content: str = "") -> dict[str, Any]:
        """File system operations — read, write, list, etc."""
        args: dict[str, Any] = {"action": action}
        if path:
            args["path"] = path
        if content:
            args["content"] = content
        return await self.client.call_tool("FileSystem", args)
