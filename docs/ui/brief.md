# UI brief: Bakery pre-orders

Status: Direction approved 2026-11-23: B. Icing · UI approved 2026-12-01
Spec: docs/spec.md (Approved 2026-11-23) · Track: product

## Product
- What it is: customers reserve bread for a pickup slot; staff see who's collecting
  next on a counter tablet and mark orders collected.
- Primary job of this UI:
  - customer: reserve bread for a pickup slot from a phone, in one short page
  - counter staff: see who is collecting next and mark their order collected
- Audience: customers are locals, regulars and passers-by, mostly on phones,
  ordering in about a minute. Counter staff are non-technical and busy, glancing at
  one tablet at arm's length. The owner does occasional admin on a tablet or laptop.
- Subject-matter vocabulary: loaves, bakes, the counter, pickup slots, the morning
  rush, paper bags, order slips, the oven schedule.

## Feel
- Three adjectives it must feel like: bright, friendly, playful
- Three it must not feel like: cold, techy, precious
- Products whose UI the audience already knows and trusts: TBD (bakery owner)
- Existing brand assets: none. Design freely; the bakery name (AC-026) is shown as
  text.

## Platforms and constraints
- Platforms: web. Customer site phone-first; counter view on a tablet; admin on
  tablet or desktop. Framework is chosen in `/design`.
- Dark mode: no. Light only.
- Languages and scripts: English only, left to right. Date, time and price formats are
  owner settings (AC-026); prices in EUR.
- Accessibility beyond WCAG 2.2 AA: none. AA is required on the customer site
  (QS-007).
- Fonts: licence must allow commercial self-hosting (OFL or similar).

- Phone order page: a sticky bar with the total and the Reserve button stays at the
  bottom of the viewport. In full-page screenshots it shows where the first screen ends.

## Scope (from the spec)
Every screen is also checked at long text and large numbers and at 200 % text, at
390, 768 and 1440.

| Screen / page | States | AC / QS ids |
|---|---|---|
| `order`: customer order page (products, date, slot, details) | default; slots partly full and full; no slots (closed date, cutoff passed); no active products; loading slots; validation errors; slot taken at submit; network error | AC-001–006, AC-024, QS-001, QS-007 |
| `confirmation`: order placed | default; many items | AC-003, AC-008 |
| `cancel`: cancel link page | confirm; cancelled; past cutoff (shows phone); link invalid | AC-009 |
| `email`: confirmation email | default; many items | AC-007 |
| `counter`: tablet counter view | default (several slots); 15 orders in one slot; empty day; search results; no match; saving a mark; save failed; undo after mark; collected and no-show lists; end-of-day no-show for all; offline with last-updated time | AC-010–015, QS-002, QS-003, QS-005 |
| `sign-in`: staff and owner sign-in | default; wrong password; throttled | AC-016, AC-023, QS-006 |
| `admin`: owner pages | products (list, edit, empty, deactivated); hours, slots and cutoff; closed dates with affected orders; bakery and privacy settings; orders with "email not sent" flag and erase-data confirm; revoke staff sessions confirm; validation and save errors | AC-008, AC-020–026, AC-030 |

## References
See `references/sources.md`. Per reference: file, URL, what it's for. At least
2 come from real products doing the same job.

## Budget
- Judge rounds per screen: 3
- Motion: none. The spec calls for no transitions.
- Stop rule: judge approves, or the budget runs out; the rest goes to gate 2

## Direction (after gate 1)
- Chosen: B. Icing
- Palette, type, layout idea and principle: see `directions/notes.md`
- What I changed in it: tokens add a stronger border (`line-strong`) for input and
  slot outlines, so they meet 3:1 non-text contrast; status colours (danger, warn,
  success) added for the counter and admin states.
  - The order slip: a tilted brand label with a hard offset shadow (`shadow.slip`). The
    direction said no shadows except the sticky CTA; dialogs, the toast and sticky bars
    also use `shadow.raised`. Approved at gate 2 (2026-12-01).
  - Digits in body text come from Baloo 2 (Atkinson's zero is slashed).
  - Type sizes are in rem so 200 % text works.

## Motion spec (after the screens pass)
None planned.
