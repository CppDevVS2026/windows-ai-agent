"""Rich terminal UI for the autonomous AI agent."""

from __future__ import annotations

import asyncio
import sys

from prompt_toolkit import PromptSession
from prompt_toolkit.formatted_text import HTML
from prompt_toolkit.history import FileHistory
from prompt_toolkit.styles import Style
from rich.console import Console
from rich.panel import Panel
from rich.table import Table

from agent.backends import create_backend
from agent.config import AgentConfig, load_config
from agent.core.agent import AutonomousAgent, TaskResult

console = Console()

PROMPT_STYLE = Style.from_dict(
    {
        "prompt": "bold cyan",
        "command": "bold white",
    }
)

BANNER = """
[bold cyan]╔══════════════════════════════════════════════════╗[/]
[bold cyan]║[/]   [bold white]Windows AI Agent[/] [dim]v1.0.0[/]                       [bold cyan]║[/]
[bold cyan]║[/]   [dim]Autonomous • Human-like • Commandable[/]        [bold cyan]║[/]
[bold cyan]╚══════════════════════════════════════════════════╝[/]
"""

HELP_TEXT = """
[bold]Commands:[/]
  [cyan]help[/]          Show this help message
  [cyan]status[/]        Show agent status and configuration
  [cyan]memory[/]        Show remembered interactions
  [cyan]shortcut[/] <name> <task>  Create a task shortcut
  [cyan]clear[/]         Clear the screen
  [cyan]quit[/] / [cyan]exit[/]   Shut down the agent

[bold]Tips:[/]
  • Just type what you want done in plain English
  • The agent will plan and execute autonomously
  • Press Ctrl+C to cancel a running task
"""


class AgentCLI:
    """Interactive CLI for commanding the AI agent."""

    def __init__(self):
        self.config: AgentConfig | None = None
        self.agent: AutonomousAgent | None = None
        self._task_running = False

    async def start(self):
        """Start the CLI application."""
        console.print(BANNER)

        # Load config
        self.config = load_config()
        console.print(f"  [dim]Backend:[/] {self.config.backend.value}")
        console.print(f"  [dim]Transport:[/] {self.config.mcp_transport.value}")
        console.print()

        # Create LLM backend
        try:
            llm = create_backend(self.config)
            available = await llm.is_available()
            if available:
                console.print(f"  [green]✓[/] LLM connected: {llm.name}")
            else:
                console.print(f"  [yellow]![/] LLM not reachable: {llm.name}")
                console.print("    [dim]Agent will attempt connection when executing tasks[/]")
        except Exception as e:
            console.print(f"  [red]✗[/] LLM error: {e}")
            return

        # Create agent
        self.agent = AutonomousAgent(
            config=self.config,
            llm=llm,
            on_status=self._on_status,
            on_step=self._on_step,
        )

        # Initialize agent
        await self.agent.initialize()
        console.print()
        console.print("  [bold green]Ready to receive commands.[/] Type [cyan]help[/] for options.")
        console.print()

        # Start interactive loop
        await self._interactive_loop()

    async def _interactive_loop(self):
        """Main interactive command loop."""
        history_file = self.config.memory_path.parent / ".ai_agent_history"
        session: PromptSession = PromptSession(
            history=FileHistory(str(history_file)),
        )

        while True:
            try:
                user_input = await asyncio.to_thread(
                    session.prompt,
                    HTML("<b><cyan>You: </cyan></b>"),
                    style=PROMPT_STYLE,
                )

                user_input = user_input.strip()
                if not user_input:
                    continue

                # Handle built-in commands
                if await self._handle_command(user_input):
                    continue

                # Execute as a task
                await self._run_task(user_input)

            except KeyboardInterrupt:
                if self._task_running:
                    console.print("\n  [yellow]Cancelling task...[/]")
                    if self.agent:
                        await self.agent.stop()
                    self._task_running = False
                else:
                    console.print("\n  [dim]Use 'quit' to exit[/]")
            except EOFError:
                break

        await self._shutdown()

    async def _handle_command(self, cmd: str) -> bool:
        """Handle built-in commands. Returns True if handled."""
        lower = cmd.lower()

        if lower in ("quit", "exit", "q"):
            await self._shutdown()
            sys.exit(0)

        if lower == "help":
            console.print(HELP_TEXT)
            return True

        if lower == "clear":
            console.clear()
            console.print(BANNER)
            return True

        if lower == "status":
            self._show_status()
            return True

        if lower == "memory":
            await self._show_memory()
            return True

        if lower.startswith("shortcut "):
            parts = cmd[9:].split(" ", 1)
            if len(parts) == 2:
                name, task = parts
                if self.agent:
                    self.agent.memory.add_shortcut(name, task)
                    await self.agent.memory.save()
                    console.print(f"  [green]Shortcut saved:[/] '{name}' -> '{task}'")
            else:
                console.print("  [red]Usage:[/] shortcut <name> <task description>")
            return True

        # Check for shortcuts
        if self.agent and self.agent.memory.get_shortcut(lower):
            return False  # Let it execute as a task with the expanded shortcut

        return False

    async def _run_task(self, task: str):
        """Run a task through the autonomous agent."""
        if not self.agent:
            console.print("  [red]Agent not initialized[/]")
            return

        # Check for shortcuts
        expanded = self.agent.memory.get_shortcut(task.lower())
        if expanded:
            console.print(f"  [dim]Expanding shortcut: {expanded}[/]")
            task = expanded

        self._task_running = True
        console.print()

        try:
            result = await self.agent.execute_task(task)
            self._display_result(result)
        except Exception as e:
            console.print(f"  [red]Error:[/] {e}")
        finally:
            self._task_running = False
            console.print()

    def _display_result(self, result: TaskResult):
        """Display task execution result."""
        console.print()

        if result.success:
            status = "[bold green]Completed[/]"
        else:
            status = "[bold yellow]Partially completed[/]"

        table = Table(show_header=False, box=None, padding=(0, 2))
        table.add_column(style="dim")
        table.add_column()

        table.add_row("Status", status)
        table.add_row("Steps", f"{result.steps_completed}/{result.total_steps}")
        table.add_row("Duration", f"{result.duration:.1f}s")
        table.add_row("Summary", result.summary)

        panel = Panel(table, title="[bold]Task Result[/]", border_style="cyan")
        console.print(panel)

    def _on_status(self, message: str):
        """Callback for agent status updates."""
        console.print(f"  [dim cyan]Agent:[/] {message}")

    def _on_step(self, current: int, total: int, description: str):
        """Callback for step progress."""
        console.print(f"  [cyan][{current}/{total}][/] {description}")

    def _show_status(self):
        """Show current agent status."""
        if not self.config:
            return

        table = Table(title="Agent Status", show_header=False, border_style="cyan")
        table.add_column("Key", style="dim")
        table.add_column("Value")

        table.add_row("Backend", self.config.backend.value)
        table.add_row("Model", self._get_model_name())
        table.add_row("Transport", self.config.mcp_transport.value)
        table.add_row("Typing Speed", self.config.typing_speed.value)
        table.add_row("Max Retries", str(self.config.max_retries))
        table.add_row("Max Steps", str(self.config.max_steps))
        table.add_row("Memory File", str(self.config.memory_path))

        if self.agent:
            table.add_row("MCP Connected", "Yes" if self.agent.mcp_client.connected else "No")
            table.add_row("Memories", str(len(self.agent.memory.interactions)))

        console.print(table)

    def _get_model_name(self) -> str:
        """Get the active model name."""
        if not self.config:
            return "unknown"
        from agent.config import LLMBackend

        if self.config.backend == LLMBackend.OLLAMA:
            return self.config.ollama_model
        elif self.config.backend == LLMBackend.HUGGINGFACE:
            return self.config.hf_model
        elif self.config.backend == LLMBackend.OPENAI:
            return self.config.openai_model
        return "unknown"

    async def _show_memory(self):
        """Display stored memories."""
        if not self.agent:
            return

        interactions = self.agent.memory.interactions
        if not interactions:
            console.print("  [dim]No memories yet. Execute some tasks first![/]")
            return

        table = Table(title=f"Memory ({len(interactions)} interactions)", border_style="cyan")
        table.add_column("#", style="dim")
        table.add_column("Task")
        table.add_column("Result")
        table.add_column("Actions")

        for i, interaction in enumerate(interactions[-10:], 1):
            status = "[green]OK[/]" if interaction["success"] else "[red]FAIL[/]"
            table.add_row(
                str(i),
                interaction["task"][:50],
                status,
                str(interaction["actions_count"]),
            )

        console.print(table)

        if self.agent.memory.shortcuts:
            console.print("\n  [bold]Shortcuts:[/]")
            for name, task in self.agent.memory.shortcuts.items():
                console.print(f"    [cyan]{name}[/] -> {task}")

    async def _shutdown(self):
        """Clean shutdown."""
        console.print("  [dim]Shutting down...[/]")
        if self.agent:
            await self.agent.shutdown()
        console.print("  [dim]Goodbye![/]")
