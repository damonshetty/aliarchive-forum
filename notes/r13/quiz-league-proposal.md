# Monthly quiz league: design proposal only (not built)

**Verdict: don't build yet.** It's cheap to describe but not safe to build on the preview today.

- **Idea:** each month a fixed 10-question quiz (from theme/assets/quizdata.js, checked against the fight CSV) gets its own thread. Logged-in members post their score, and staff pin a top 10 at month end.
- **Simplest safe version:** no custom code. A staff-made monthly topic, Discourse's built-in poll for the answers, and a leaderboard post edited by hand. No personal data beyond usernames already on the site.
- **Why not now:**
  1. Approval-only sign-up is on and there are no members yet, so a leaderboard would be empty.
  2. Auto-scoring needs a plugin or a server-side store, which adds an attack surface and work for moderators. The client-side quiz can be faked, so scores can't be trusted.
  3. Prizes would bring in UK prize-competition rules, so there should be no prizes and no paid entry.
- **Legal:** don't call it "The Greatest Quiz" or use other slogans (brand lint catches this). Questions are facts, sourced to the fight record (Wikipedia).
- **Decision for the owner:** after launch, run month 1 by hand (topic plus poll). Only think about a plugin if more than about 30 people take part.
