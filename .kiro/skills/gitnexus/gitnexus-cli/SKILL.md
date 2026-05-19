---
name: gitnexus-cli
description: "Use when the user needs to run GitNexus CLI commands like analyze/index a repo, check status, clean the index, generate a wiki, or list indexed repos. Examples: \"Index this repo\", \"Reanalyze the codebase\", \"Generate a wiki\""
---

# GitNexus CLI Commands

All commands work via `npx` — no global install required.

## Commands

### analyze — Build or refresh the index

```bash
npx gitnexus analyze
```

Run from the project root. This parses all source files, builds the knowledge graph, writes it to `.gitnexus/`.

| Flag           | Effect                                                           |
| -------------- | ---------------------------------------------------------------- |
| `--force`      | Force full re-index even if up to date                           |
| `--embeddings` | Enable embedding generation for semantic search (off by default) |
| `--skip-agents-md` | Không update AGENTS.md (dùng khi muốn bảo vệ context custom) |
| `--no-stats`   | Không in stats sau khi analyze                                   |
| `--name`       | Đặt tên repo trong registry                                      |

**Khi nào chạy:** Lần đầu trong project, sau thay đổi code lớn, hoặc khi `gitnexus://repo/hospital-management/context` báo index stale.

**Lệnh an toàn cho repo này (không update AGENTS.md):**
```bash
npx gitnexus analyze --skip-agents-md --no-stats --name hospital-management
```

### status — Check index freshness

```bash
npx gitnexus status
```

Shows whether the current repo has a GitNexus index, when it was last updated, and symbol/relationship counts.

### clean — Delete the index

```bash
npx gitnexus clean
```

Deletes the `.gitnexus/` directory and unregisters the repo from the global registry.

| Flag      | Effect                                            |
| --------- | ------------------------------------------------- |
| `--force` | Skip confirmation prompt                          |
| `--all`   | Clean all indexed repos, not just the current one |

### list — Show all indexed repos

```bash
npx gitnexus list
```

Lists all repositories registered in `~/.gitnexus/registry.json`.

### wiki — Generate documentation from the graph

```bash
npx gitnexus wiki
```

Generates repository documentation from the knowledge graph using an LLM. Requires an API key.

## After Indexing

1. **Read `gitnexus://repo/hospital-management/context`** to verify the index loaded
2. Use the other GitNexus skills (`exploring`, `debugging`, `impact-analysis`, `refactoring`) for your task

## Troubleshooting

- **"Not inside a git repository"**: Run from a directory inside a git repo
- **Index is stale after re-analyzing**: Restart Kiro/IDE to reload the MCP server
- **Embeddings slow**: Omit `--embeddings` (it's off by default)
- **GitNexus unavailable**: Fallback to `rg` (ripgrep) + đọc source liên quan và report ngắn
