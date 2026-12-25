---
name: cache-rate
description: 查看 Codex 本地提示词缓存命中率、缓存输入 token 和未命中量。Use for Codex prompt cache hit rate and recent session usage.
---

Run node with the absolute path to meter.mjs next to this SKILL.md, without changing the working directory. For recent sessions append --recent. For a specific session append --id followed by its UUID. Never use --watch in a tool call.
Report the session ID prefix, cumulative input, cached, uncached and percentage, plus the last request separately in the user's language. If the script reports unavailable data or falls back to latest active session, say so. Do not read or display raw logs. This measures the fraction of input tokens served from cache, not the fraction of requests.
