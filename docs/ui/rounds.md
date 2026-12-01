# Judge rounds

Budget: 3 rounds per screen. Shots in `shots/r<n>/` (git-ignored).

## Round 1 (2026-11-23)

Shots: one full-page image per screen per width (all states stitched).
Checks: `capture.cjs checks --tokens-css tokens.css` ok on all 7 screens and
components before judging.

Verdicts: all 7 `changes required`.

| Screen | Ref | Distinct | Hierarchy | Restraint | Copy | Usability | Failed must-pass |
|---|---|---|---|---|---|---|---|
| order | 2 | 2 | 3 | 3 | 4 | 3 | states, legible, responsive |
| confirmation | 2 | 2 | 3 | 3 | 4 | 3 | states |
| cancel | 2 | 2 | 3 | 3 | 3 | 3 | states, responsive |
| email | 3 | 2 | 3 | 4 | 3 | 3 | states |
| counter | 2 | 2 | 3 | 3 | 3 | 2 | states, legible, responsive |
| sign-in | 2 | 2 | 3 | 3 | 4 | 3 | states |
| admin | 3 | 2 | 3 | 4 | 4 | 3 | states, legible, responsive |

### Findings shared by every screen, and what changed
- **No long-text, large-number or 200 % text states.** Added a "long names and large
  numbers" state (long bakery name, long product name, 3-digit quantities, totals
  over €1,000) and a "200 % text" state to every screen. Text tokens moved from px to
  rem so 200 % text works; each state is now its own file, and 200 % states set the
  root font size.
- **Shots were unreadable when downscaled** (the order judge measured 17 px text as
  11 px and 44 px buttons as 20 px). Now one image per state per width.
- **Header out of line with content at 768/1440.** Header and content share one
  `.col` container on every screen.
- **Slashed zero reads as code.** Digits in the body font now come from Baloo 2
  (`fonts/app-fonts.css`, unicode-range override); Atkinson stays for letters.
- **No memorable element.** Added one loud device: the order slip
  (`.slip`, brand fill, `shadow-slip` hard offset, −2° tilt) for the order code on
  confirmation, email and cancel, and as the "Counter"/"Owner" label on sign-in.
- **Callout left-stripe looks like a template.** Alerts now use a full 2 px outline
  in the status colour plus the soft fill.
- **Not adopted: "put one word of the headline in the accent colour".** Four judges
  suggested it from the concept shots. The `frontend-design` skill lists the
  single-accented headline word as a top tell of generated pages, and the slip
  already gives each screen its one loud element.
- **Not adopted: pink→peach gradient background.** The approved direction B is flat
  colour on purpose (direction notes: gradients were the card-kit default).

### Per screen
- **order**: tablet now uses the two-column layout from 720 px; added a sticky phone
  order bar (total + Reserve); added the "cutoff passed for tomorrow" state; H1 is
  `text-4xl` on desktop; slot tiles are pills; product rows stack price and stepper
  under the name in narrow panels; helper text no longer bold; subhead cut to one
  sentence.
- **confirmation**: date, time and place moved into the first card under the
  headline; order code is the slip; cancel deadline at body size in the text colour;
  "Back to Mill Lane Bakery" link added; duplicate baguette line removed from the
  fixture.
- **cancel**: badge sized to content; total added; one button rule (stacked full width
  on phone, side by side from 600 px); "Keep my order" is a secondary pill; link-not-
  valid state has Call and Go-to-order-page actions; confirm state says until when
  and what happens to the slot.
- **email**: inbox row with subject and preview added; pickup date and time in their
  own display block; code is the slip; cancel became a quiet link after its deadline;
  phone is a link; fallback-font state added; phone number in Dutch format.
- **counter**: no-show list added; tab counts match each state and sit in badges;
  next slot has a "Next" badge and a brand outline; rows are hairline-separated in one
  panel per slot (about 64 px each); action renamed "Mark collected" (filled for the
  next slot, outlined for later ones); saving uses a readable busy style; save failed
  says why; undo in lists is a secondary pill; toast moved to the top of the list;
  end-of-day dialog sits over the dimmed page; phone tabs scroll.
- **sign-in**: focus, signing-in and long-name states; Show/Hide on the password; the
  throttled state gives a clock time; owner variant has its own session note.
- **admin**: tabs scroll on phone; two-column panels from 720 px; status badge moves
  under the name on phone; each weekday has open/close time inputs; "Remove" became
  "Reopen" with a confirm; "Email not sent" row says what the owner can do; list
  width capped; sticky save bar on bakery details; "Needs you" became
  "2 orders to contact"; dialogs sit over the dimmed page.

## Round 2 (2026-11-25)

Shots: one image per state per width (58 states). Checks ok on every state file.
Process deviation: the judge folders also held `tokens.json`, the direction notes and
my reasons for not adopting two round 1 suggestions. The skill allows only the brief,
rubric, references, shots and previous verdict. Round 3 folders follow the rule.

Verdicts: all 7 `changes required`. Most round 1 findings fixed.

| Screen | Ref | Distinct | Hierarchy | Restraint | Copy | Usability | Failed must-pass |
|---|---|---|---|---|---|---|---|
| order | 3 | 2 | 3 | 4 | 4 | 3 | responsive |
| confirmation | 3 | 3 | 4 | 4 | 4 | 4 | responsive |
| cancel | 3 | 3 | 3 | 4 | 4 | 4 | none |
| email | 3 | 4 | 3 | 4 | 3 | 4 | responsive |
| counter | 3 | 3 | 3 | 3 | 4 | 3 | states, responsive |
| sign-in | 3 | 2 | 3 | 4 | 4 | 4 | responsive |
| admin | 3 | 2 | 3 | 4 | 3 | 3 | responsive |

### Shared fixes for round 3
- 200 % text: two-column layouts, slot grid and summary lines now switch on
  container queries in rem, so they collapse when text grows; quantities and
  "box of 4" use non-breaking spaces; target and control sizes moved to rem.
- Day chips wrap instead of scrolling, so the chosen day is always visible.
- Tabs wrap instead of scrolling under a fade (counter, admin); count badges keep
  their shape.
- Dialog scrims fill the viewport (state min-height 100vh).
- `text-wrap: balance` on headings and `pretty` on body text against lone words.
- Alerts: soft fill and coloured title, no box border (sign-in judge: read as a
  second field).
- Inline links no longer pad onto their own line.
- Digit glyphs from Baloo 2 get `size-adjust: 108%` to match Atkinson's letters.
- Brief now lists the deviations from the approved direction for gate 2: order slip
  with hard offset shadow, `shadow.raised` on dialogs/toast/sticky bars, Baloo digits,
  rem type.

### Per screen
- **order**: "Your order" heading is a small slip; prices line up (controls share one
  width); disabled CTA readable with one wording; cancel deadline follows the chosen
  day; alert spacing.
- **confirmation**: "See you Saturday at 09:30"; slip beside the date at tablet width
  and larger; cancel note on the peach accent; "Order more bread" button; email wraps
  after the @.
- **cancel**: slip and date in every state; chip dropped; "Keep my order" in a quiet
  cocoa outline so red is only on the destructive action; shorter "Cancel order";
  clearer broken-link copy.
- **email**: links inline; total fixed (€53.00); plural fixed; cancel sentence
  rewritten; real fallback-font state with a flat slip; date and slip side by side.
- **counter**: search shows the query with a Clear button; offline count and
  timestamps consistent per state; only the next order is a solid button; denser rows,
  list capped in width; toast pinned to the bottom with an Undo pill; single
  no-show per order (AC-015) plus "Mark all 3 no-show"; empty day names the date.
- **sign-in**: card centred vertically from 720 px with the 48 px heading; slip carries
  the bakery name and "Counter"/"Owner"; owner wrong-password and throttled states;
  input disabled while signing in; owner session note removed (the spec sets 30 days
  for staff only).
- **admin**: Sign out is a text link on the content edge; single-column panels
  capped at the list width; Open toggle sits next to each day's times and time values
  use the text colour; one "Save hours and slots" button; wrong order code fixed;
  "Erase details" on each row; save bar lifted with a shadow; long-name Orders state.

### Not adopted
- Accent-coloured headline word (round 1 reason stands).
- Pill-shaped text inputs (sign-in judge): inputs keep `radius.md` so textareas and
  inputs match; listed for gate 2.
- "Accept a comma decimal" for prices (admin judge): that's input behaviour the spec
  doesn't set; the mockup shows "Use numbers only, like 4,80" and it's raised as an
  open question.

## Round 3 (2026-12-01): last round in the budget

Shots: one image per state per width (62 states). Checks ok on every state file.
Judge folders held only the brief, rubric, references, shots and a condensed round 2
verdict.

| Screen | Ref | Distinct | Hierarchy | Restraint | Copy | Usability | Must-pass | Verdict | Blocking left |
|---|---|---|---|---|---|---|---|---|---|
| order | 3 | 3 | 3 | 4 | 4 | 3 | all pass | changes required | 0 |
| confirmation | 3 | 3 | 4 | 4 | 4 | 4 | all pass | changes required | 0 |
| cancel | 3 | 3 | 4 | 4 | 4 | 4 | all pass | changes required | 0 |
| email | 4 | 4 | 4 | 5 | 4 | 4 | all pass | **approve** | 0 |
| counter | 3 | 3 | 3 | 4 | 4 | 3 | states, responsive fail | changes required | 7 |
| sign-in | 3 | 3 | 3 | 4 | 4 | 4 | responsive fail | changes required | 1 |
| admin | 3 | 2 | 3 | 4 | 3 | 3 | responsive fail | changes required | 3 |

### Blocking findings carried to gate 2 (not fixed, not judged again)
- **counter**: toast covers the last row's button at 390 (06); Collected count 2 at
  09:42 after 13 at 09:41 (07); save-failed state shows 2 orders under "To collect 4"
  (05); confirm-all dialog drawn over a background without the no-show buttons (10);
  offline rows still show live "Mark collected" buttons (12); 200 % at 1440 tabs
  stack in a column beside the search field (13); count badge digit touches its ring
  at 200 % (13).
- **sign-in**: long bakery name shows twice and wraps badly in the slip (09).
- **admin**: reopen-dialog scrim stops 70 px short at 390 (06); "Sign out" drops to its
  own line with a long bakery name (11, 12, 13); empty-state card 1136 px wide at 1440
  (03).

### Quality items repeated by several judges
- The order slip is the only subject-specific device; judges want it larger and more
  present (order, confirmation, cancel, sign-in) and want it in the counter and admin.
- One accent-coloured word in the headline (order, cancel, sign-in). Still not
  adopted; see round 1.
- Wrapped item names should hang under the name, not the quantity (confirmation,
  cancel); prices at 200 % sit too far from their item (confirmation, cancel, email).
- Text inputs at `radius.md` under pill buttons (sign-in).

## After round 3: fixes before approval (2026-12-01, not judged)

Asked to "fix and approve". All 11 blocking findings fixed; not re-judged (budget
spent). Checks ok on all 62 state files; `tokens.py --check --verify` ok.
- counter: list padding clears the pinned toast; sample counts consistent across
  states (collected 1 → 2 after Ana; no-show view 1/2/2); save-failed shows all four
  orders; confirm-all dialog drawn over the times-passed screen; offline rows'
  buttons disabled and the banner says when marking works again; header tabs switch
  layout on a rem container query so 200 % text keeps them under the search; count
  badges sized in em.
- sign-in: top wordmark removed, so the bakery name shows once, in the slip, wrapped
  balanced at 24ch.
- admin: dialog scrim spread raised to 400vmax so tall phone pages are fully dimmed;
  header is a two-column grid so Sign out stays top-right; empty state uses the list
  width; Bakery details gained date, time and price format fields (AC-026).

UI approved 2026-12-01 by the repo owner, including the deviations from direction B
listed in `brief.md`.

2026-12-01: owner decided the price field accepts a comma or a dot (spec AC-027); admin edit error copy updated to match. Reference shots sourced to Dribbble ("Scoopy").
