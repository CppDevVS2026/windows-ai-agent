"""MCP Client — connects to Windows-MCP server for OS automation."""

from agent.mcp_client.client import MCPClient
from agent.mcp_client.tools import WindowsTools

__all__ = ["MCPClient", "WindowsTools"]
