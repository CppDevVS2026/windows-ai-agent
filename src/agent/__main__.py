"""Entry point for the Windows AI Agent."""

import asyncio
import sys


def main():
    """Main entry point."""
    from agent.cli.app import AgentCLI

    cli = AgentCLI()

    try:
        if sys.platform == "win32":
            asyncio.set_event_loop_policy(asyncio.WindowsProactorEventLoopPolicy())
        asyncio.run(cli.start())
    except KeyboardInterrupt:
        print("\nShutting down...")


if __name__ == "__main__":
    main()
