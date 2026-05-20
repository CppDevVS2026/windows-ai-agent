"""MCP Client for connecting to Windows-MCP server."""

from __future__ import annotations

import asyncio
import json
import logging
import subprocess
from typing import Any

import httpx

from agent.config import AgentConfig, MCPTransport

logger = logging.getLogger(__name__)


class MCPClient:
    """Client that connects to a Windows-MCP server via stdio, SSE, or HTTP."""

    def __init__(self, config: AgentConfig):
        self.config = config
        self._process: subprocess.Popen | None = None
        self._request_id = 0
        self._connected = False
        self._active_transport: MCPTransport = config.mcp_transport

    @property
    def connected(self) -> bool:
        return self._connected

    async def connect(self) -> bool:
        """Establish connection to the MCP server."""
        if self.config.mcp_transport == MCPTransport.STDIO:
            return await self._connect_stdio()
        elif self.config.mcp_transport in (MCPTransport.SSE, MCPTransport.HTTP):
            return await self._connect_http()
        return False

    async def _connect_stdio(self) -> bool:
        """Start the MCP server as a subprocess and communicate via stdio."""
        try:
            cmd_parts = self.config.mcp_server_command.split()
            self._process = subprocess.Popen(
                cmd_parts,
                stdin=subprocess.PIPE,
                stdout=subprocess.PIPE,
                stderr=subprocess.PIPE,
                text=True,
            )
            self._connected = True
            self._active_transport = MCPTransport.STDIO
            logger.info("Connected to Windows-MCP via stdio")
            return True
        except (FileNotFoundError, OSError) as e:
            logger.error(f"Failed to start MCP server: {e}")
            return False

    async def _connect_http(self) -> bool:
        """Connect to MCP server via HTTP/SSE."""
        try:
            async with httpx.AsyncClient(timeout=5.0) as client:
                resp = await client.get(f"{self.config.mcp_server_url}/health")
                if resp.status_code == 200:
                    self._connected = True
                    self._active_transport = MCPTransport.HTTP
                    logger.info("Connected to Windows-MCP via HTTP")
                    return True
        except (httpx.ConnectError, httpx.TimeoutException):
            pass
        logger.warning("MCP server not available via HTTP, attempting stdio fallback")
        return await self._connect_stdio()

    async def call_tool(self, tool_name: str, arguments: dict[str, Any] = None) -> dict[str, Any]:
        """Call a tool on the MCP server."""
        if not self._connected:
            raise RuntimeError("Not connected to MCP server")

        arguments = arguments or {}

        if self._active_transport == MCPTransport.STDIO:
            return await self._call_stdio(tool_name, arguments)
        else:
            return await self._call_http(tool_name, arguments)

    async def _call_stdio(self, tool_name: str, arguments: dict[str, Any]) -> dict[str, Any]:
        """Send JSON-RPC request via stdio."""
        self._request_id += 1
        request = {
            "jsonrpc": "2.0",
            "id": self._request_id,
            "method": "tools/call",
            "params": {
                "name": tool_name,
                "arguments": arguments,
            },
        }

        if self._process and self._process.stdin and self._process.stdout:
            request_str = json.dumps(request) + "\n"
            self._process.stdin.write(request_str)
            self._process.stdin.flush()

            response_line = await asyncio.to_thread(self._process.stdout.readline)
            if response_line:
                response = json.loads(response_line)
                if "result" in response:
                    return response["result"]
                elif "error" in response:
                    raise RuntimeError(f"MCP Error: {response['error']}")

        return {"error": "No response from MCP server"}

    async def _call_http(self, tool_name: str, arguments: dict[str, Any]) -> dict[str, Any]:
        """Send tool call via HTTP."""
        payload = {
            "jsonrpc": "2.0",
            "id": self._request_id,
            "method": "tools/call",
            "params": {
                "name": tool_name,
                "arguments": arguments,
            },
        }
        self._request_id += 1

        async with httpx.AsyncClient(timeout=60.0) as client:
            resp = await client.post(
                f"{self.config.mcp_server_url}/mcp",
                json=payload,
            )
            resp.raise_for_status()
            data = resp.json()
            if "result" in data:
                return data["result"]
            elif "error" in data:
                raise RuntimeError(f"MCP Error: {data['error']}")
            return data

    async def list_tools(self) -> list[dict[str, Any]]:
        """List available tools on the MCP server."""
        if self._active_transport == MCPTransport.STDIO:
            return await self._list_tools_stdio()
        return await self._list_tools_http()

    async def _list_tools_stdio(self) -> list[dict[str, Any]]:
        """List tools via stdio."""
        self._request_id += 1
        request = {
            "jsonrpc": "2.0",
            "id": self._request_id,
            "method": "tools/list",
            "params": {},
        }

        if self._process and self._process.stdin and self._process.stdout:
            request_str = json.dumps(request) + "\n"
            self._process.stdin.write(request_str)
            self._process.stdin.flush()

            response_line = await asyncio.to_thread(self._process.stdout.readline)
            if response_line:
                response = json.loads(response_line)
                if "result" in response:
                    return response["result"].get("tools", [])

        return []

    async def _list_tools_http(self) -> list[dict[str, Any]]:
        """List tools via HTTP."""
        payload = {
            "jsonrpc": "2.0",
            "id": self._request_id,
            "method": "tools/list",
            "params": {},
        }
        self._request_id += 1

        async with httpx.AsyncClient(timeout=10.0) as client:
            resp = await client.post(
                f"{self.config.mcp_server_url}/mcp",
                json=payload,
            )
            resp.raise_for_status()
            data = resp.json()
            if "result" in data:
                return data["result"].get("tools", [])
            return []

    async def disconnect(self):
        """Disconnect from the MCP server."""
        if self._process:
            self._process.terminate()
            try:
                self._process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                self._process.kill()
            self._process = None
        self._connected = False
        logger.info("Disconnected from MCP server")
