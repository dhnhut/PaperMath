# Login design

This is a draft. Nothing here is built yet. Items marked **To decide** are open, and items marked **Assumption** need a check.

## Login by phase

The phases come from the [plan](../plan.md).

| Phase                  | Who can log in                                 | What we build for login                                                                                                                                                           |
| ---------------------- | ---------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1. Test the risky part | Nobody                                         | Nothing.                                                                                                                                                                          |
| 2. MVP                 | Nobody. The site is private.                   | Child picker with a separate profile for each child. The child only uses paper.                                                                                                   |
| 3. Ready to show       | Parents                                        | Google sign-in. A demo video replaces a demo button.                                                                                                                              |
| 4. Improve             | Parents                                        | Email and password, with email check and password reset, if it is needed.                                                                                                         |
| 5. Student accounts    | Parents and students                           | For a child under 16, only a parent can create the login. It connects to the child's existing profile, so progress is kept. Students see the whole curriculum and their progress. |
| 6. Open to more people | Parents, and students with or without a parent | Students aged 16 or over can register alone and use all features. The age can be changed in the admin panel.                                                                      |

## 1. Summary

- **Until phase 5, only parents sign in.** Children work on paper and do not have a login.
- After sign-in, the parent sees a **child picker** ("Who is practising today?"). This is not a login. It only chooses which child the next worksheet is for.
- Sign-in options: **Google** in phase 3, then **email and password** in phase 4 or later. **Passkeys** after that. **Apple** is not planned, because PaperMath is web only.
- There is no "Try the demo" button. A demo video shows the app.
- Targets: WCAG 2.2 AA, NIST SP 800-63B-4 password rules, OWASP good practice, NZ Privacy Act 2020 (including IPP 3A), and ready for COPPA before a later US launch.

## 2. Screens

| Screen                          | Phase      | Purpose                                                                               | Notes                                                                                                                                                 |
| ------------------------------- | ---------- | ------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------- |
| Who is practising today?        | 2          | Child picker. In phase 2 it is the first screen. From phase 3 it comes after sign-in. | Big cards with nickname, year level and an avatar (no photos). "Add a child" card. Adding the first child shows the child privacy notice (section 6). |
| Sign in                         | 3          | Main entry for returning parents.                                                     | Wireframe in section 3.                                                                                                                               |
| Create account                  | 3          | New parent signs up.                                                                  | Phase 3: with Google. Phase 4 or later: also with email, password and a first name. Must confirm "I am 18+ and a parent or legal guardian".           |
| Check your email                | 4 or later | Email verification.                                                                   | Link valid 24 hours. Button to resend (rate limited). The parent can look around, but cannot add a child until the email is verified.                 |
| Forgot password, reset password | 4 or later | Recover the account.                                                                  | Link valid 30 minutes, one use only. Signs out all other sessions after reset.                                                                        |

## 3. Sign-in screen

Mobile first, because the parent uses a phone to check answers. On desktop, the same card is centred, with a maximum width of about 420 px.

```text
+--------------------------------------+
|  [logo]   PaperMath                  |
|                                      |
|  Kia ora! Sign in to plan your       |
|  child's next maths sheet.           |
|                                      |
|  [  G   Continue with Google      ]  |  (phase 3)
|  [  key Sign in with a passkey    ]  |  (later)
|                                      |
|  ------------- or -------------      |  (from here to "Create an
|                                      |   account": phase 4 or later)
|  Email                               |
|  [________________________________]  |
|  Password                    [Show]  |
|  [________________________________]  |
|  Forgot password?                    |
|                                      |
|  [            Sign in             ]  |
|                                      |
|  New here?  Create an account        |
|                                      |
|  Privacy  -  Terms  -  Help          |  (phase 3)
+--------------------------------------+
```

- One screen has the Google button and the email form together. This is simpler than "email first, then password", and fine while there are no company (SSO) accounts.
- Labels stay visible above the fields. No placeholder-only labels.
- Correct `autocomplete` values: `email`, `current-password`, `new-password`, `webauthn`. Paste is allowed. Password managers must work.
- "Show" toggles the password text. It is a real button with an accessible name.
- The "Sign in" button shows a spinner and is disabled while the request runs, to stop double submits.
- After sign-in, go to the page the parent wanted (safe, same-site redirects only), or to the child picker.

## 4. How children get in

- **Phases 2 to 4: they do not.** The child only uses paper. The parent picks the child on the child picker screen. Nothing on that screen is a credential.
- **Phase 5: student login.** For a child under 16, a parent turns on the login for the child's profile. If a child under 16 tries to register alone, the app asks them to get a parent. **To decide:** how the student signs in, for example with a username or a PIN.
- **Phase 6: 16 or over.** Students can register alone and use all features without a parent. The age is a setting in the admin panel.
- Not in scope: school or teacher class codes.

## 5. Security rules

| Topic               | Rule                                                                                                                                                                                                                                                                                                                                          |
| ------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Passwords           | NIST SP 800-63B-4: at least 15 characters if the password is the only factor (8 if used with MFA). Allow at least 64 characters and all characters, including spaces and emoji. No "must have a symbol" rules. No forced changes. Block common and breached passwords, for example with a k-anonymity check against a breached-password list. |
| Storage             | Hash with Argon2id. Never log passwords or tokens.                                                                                                                                                                                                                                                                                            |
| Account enumeration | Same message whether or not the email exists: "Email or password is not correct" and "If an account exists, we sent you an email". On sign-up with a used email, show "Check your email" and send a "You already have an account" email.                                                                                                      |
| Brute force         | Rate limit per account and per IP, with growing delays. No hard lock-out, because attackers could lock real parents out. Show a bot check (CAPTCHA) only after several failures.                                                                                                                                                              |
| Sessions            | Secure, HttpOnly, SameSite=Lax cookie. CSRF protection on forms. Idle timeout and absolute timeout. **Assumption:** 30 days "remember me" on a personal phone. New session ID after sign-in.                                                                                                                                                  |
| Sensitive actions   | Ask the parent to sign in again before deleting a child, exporting data, changing email or password, or deleting the account.                                                                                                                                                                                                                 |
| Alerts              | Email the parent on sign-in from a new device, and after a password or email change.                                                                                                                                                                                                                                                          |
| MFA                 | Optional authenticator app (TOTP) later. Passkeys already count as strong sign-in.                                                                                                                                                                                                                                                            |
| Build or buy        | **To decide:** a managed login provider (less work), or a proven open-source library on our own database (more work, more control). Never write crypto ourselves either way.                                                                                                                                                                  |

## 6. Privacy

- **Collect the minimum.** Parent: email, first name, password hash (or Google ID). Child: nickname, year level, avatar choice. No child name, birthday, school, photo or email.
- **From phase 5** we also need the student's birth month and year, to apply the age rule. Update the privacy notice and the privacy rules in [AGENTS.md](../../AGENTS.md) before this phase. Student login for US children under 13 also needs a COPPA check first.
- **Sign-up checkboxes.** Required: "I am 18+ and a parent or legal guardian" and "I agree to the Terms and Privacy notice". Optional and unticked: product news emails.
- **Child privacy notice** when the parent adds the first child: what we store, why, how long, who can see it, and how to delete it. Plain words, short. This also covers NZ **IPP 3A** (in force since 1 May 2026), because we collect information about the child from the parent, not from the child.
- **Delete and export** are in Settings and work without contacting us.
- **Google sign-in** asks only for the basic scopes (openid, email, profile). No contacts or Drive.
- **COPPA (US, later).** **Assumption:** COPPA may not strictly apply in the first version, because children do not use the app online. We still design for it: parent-only accounts, a written data retention policy, and a verifiable parental consent step ready before a US launch. Get a legal check before launching in the US.

## 7. Accessibility (WCAG 2.2 AA)

- **Accessible Authentication (3.3.8):** no puzzles or memory tests to sign in. Paste and password managers are allowed. Passkeys and Google help here too.
- **Errors:** a message next to each field plus an error summary at the top. Move focus to the summary. Announce with an ARIA live region. Never use colour alone.
- **Targets:** buttons at least 44 x 44 px (the WCAG minimum is 24 x 24).
- Text contrast at least 4.5:1. Works at 200% zoom and 320 px width. Full keyboard use with a visible focus ring. Tested with VoiceOver and TalkBack.
- Plain English, short sentences. Many parents are not native English speakers.

## 8. Error and edge states

| Case                                              | What the parent sees                                                                                          |
| ------------------------------------------------- | ------------------------------------------------------------------------------------------------------------- |
| Wrong email or password                           | "Email or password is not correct." Link to reset. Email field keeps its value.                               |
| Empty or badly formed email                       | "Enter an email address like name@example.com." Shown after leaving the field or on submit, not while typing. |
| Too many tries                                    | "Too many tries. Please wait 1 minute and try again." Then a bot check.                                       |
| Email not verified                                | Signed in, with a banner: "Please verify your email to add a child." Resend button.                           |
| Weak or breached password (sign-up, reset)        | "This password is in a list of leaked passwords. Please choose another." Live length counter.                 |
| Reset or verify link expired or used              | "This link has expired." Button to send a new one.                                                            |
| Google sign-in cancelled                          | Back to the sign-in screen, no error message.                                                                 |
| Google email matches an existing password account | Ask for the password once to link the accounts. Never link silently.                                          |
| No internet                                       | "You are offline. Check your connection and try again." Form values kept.                                     |
| Server error                                      | "Something went wrong on our side. Please try again." Show a short reference code that matches our logs.      |
| Session expired                                   | Back to sign-in with "Please sign in again", then return to the same page.                                    |
| Cookies blocked                                   | "Please allow cookies for this site to sign in."                                                              |

## 9. How to test it

- Unit and API tests for every row in section 8.
- End-to-end tests with Playwright for sign-up, sign-in and reset, each in the phase where it is built.
- Automated accessibility checks (for example axe) in CI, plus one manual screen reader pass per release.
- Security checks against the OWASP ASVS authentication and session sections. Short threat model: credential stuffing, account takeover, reset link theft, session theft.
- Metrics with no personal data: sign-in success rate, time to sign in, failure reasons, sign-up to first worksheet.

## 10. Decisions

Decided:

- Google only in phase 3. Email and password in phase 4 or later, if it is needed.
- Students get their own login in phase 5. Until then, children use paper only.

To decide:

- Password minimum: 15 characters (NIST) or a friendlier 12?
- Managed login provider, or an open-source library on our own database?
- Keep the "Kia ora" greeting?
- Hosting region: Australia or New Zealand?

## Sources

- [NIST SP 800-63B-4: authenticators](https://pages.nist.gov/800-63-4/sp800-63b/authenticators)
- [NZ Privacy Commissioner: IPP 3A](https://www.privacy.org.nz/focus-areas/ipp3a)
- [NZ Privacy Commissioner: privacy principles](https://www.privacy.org.nz/the-privacy-act-and-codes/privacy-principles/)
- [US Federal Register: COPPA rule, 2025](https://www.federalregister.gov/documents/2025/04/22/2025-05904/childrens-online-privacy-protection-rule)
- [W3C: Accessible Authentication](https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum.html)
