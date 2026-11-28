# Site-wide notice (Admin > Settings > global_notice): needs changing

The live global notice currently says "No tracking or analytics". That stops being true when GA4
is on, so it MUST change in the same step as the component install.

Current:
Ali Archive only uses essential cookies needed to log in and keep the site secure. No tracking or analytics. <a href="/t/cookie-notice/17">Cookie Notice</a> · <a href="/t/privacy-policy/16">Privacy</a>

Proposed (keeps a notice, no false claim, adds a settings link that the component handles):
Ali Archive uses essential cookies to log in and keep the site secure. Analytics cookies are used only if you accept them. <a href="/t/cookie-notice/17">Cookie Notice</a> · <a href="/t/privacy-policy/16">Privacy</a> · <a href="#cookie-settings">Cookie settings</a>

Alternative: clear global_notice altogether, because the banner and the footer link already do the job.
