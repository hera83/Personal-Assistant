# Mailbox (manager)

**Formål:** fanen **Indstillinger → Postkasse** (step 20): assistentens postkasse i api og brugerne i web, der kan vælges som ejer.
**Brug det når:** en administrator ser, gemmer, tester eller fjerner postkassen.
**Brug det ikke til:** mails (siden **Mail** kalder `services/AssistantApi/` direkte) og systemets mails (`managers/Users/`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Postkassen fra api (eller `null`) og de aktive brugere, der kan være ejer. |
| `SaveAsync(SaveMailboxRequestDto request)` | Gemmer i api. 400 med fejlen på feltet. |
| `TestAsync()` | **Test forbindelse** i api: IMAP og SMTP hver for sig. |
| `DeleteAsync()` | Fjerner postkassen og de hentede mails i api. Mails på serveren røres ikke. |
