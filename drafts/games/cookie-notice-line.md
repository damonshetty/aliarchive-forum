# Draft line for the Cookie Notice (legal/03-cookie-notice.md): games stored on the device

**Draft only. Not applied to the live forum or to `legal/03-cookie-notice.md`.** For the owner to review with the rest of the
legal placeholders. Whether saving a best score needs consent under PECR, or only this line, is the owner's call.

Proposed new row for the storage table, after "Local storage":

| Name | Purpose | Duration |
|---|---|---|
| Local storage `aa-g-fotd`, `aa-g-hilo`, `aa-g-who`, `aa-g-weigh`, `aa-g-heavier` | If you play one of the games, your best score (and, for the daily games, that day's answers so a reload doesn't reset them) is saved on your device only. It is never sent to us or anyone else, and there are no accounts, leaderboards or streaks. | Until you clear your browser's site data |

What the code stores (`theme/javascripts/discourse/api-initializers/aa-games.js`): `aa-g-<game>` as JSON, holding the best score
or run and, for Fight of the Day and the daily Weigh-In, the day number and that day's guesses or score. Nothing else.
