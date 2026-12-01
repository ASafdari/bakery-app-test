# Directions

Three directions for the customer order page (AC-001–006) and the core components,
including one counter-view row. Same content in each. Sample data only: the bakery
name "Mill Lane Bakery", the products and the prices are placeholders for owner
settings (AC-020, AC-026), not brand facts.

Brief: bright, friendly, playful; not cold, techy, precious. No brand assets.
Light only.

Each direction is its own file (`a-sticker.html`, `b-icing.html`, `c-enamel.html`)
with one `:root` block. `index.html` links them.

## A. Sticker sheet
- **Principle:** the order is a paper bag you're labelling. One loud device: the
  round price sticker, which also marks the chosen slot.
- **Palette:** Flour `#FFFFFF` (surface) · Butter `#FFE066` (highlight surface) ·
  Jam `#D7263D` (brand, actions) · Plum ink `#2A1638` (text) · Crumb `#6B5E73`
  (muted text) · Dough `#F3ECF5` (quiet surface).
- **Type:** Bricolage Grotesque (OFL) 800 for headings, at 40/28/20 px. Figtree (OFL)
  400/600 for body, 17/15 px. Ratio about 1.4.
- **Layout:** left-aligned single column on phone; at 1440 the products sit left and a
  butter-yellow "bag" summary panel sticks on the right. Slots are a grid of rounded
  tickets; full slots are struck through.
- **Review against defaults:** first draft used a cream background and a red serif
  headline, which is default #1 (cream and terracotta). Changed to pure white with a
  butter-yellow panel and a plum ink, and a grotesque instead of a serif.

## B. Icing
- **Principle:** soft and sweet, taken from the supplied references' pink warmth, but
  with flat colour instead of gradients and photos. One loud device: the big pink
  "Reserve" pill that carries the slot and total.
- **Palette:** Icing `#FFF0F3` (page) · Card `#FFFFFF` · Strawberry `#C2185B` (brand,
  actions, AA on white) · Peach `#FFC9A9` (selected and accent surface) · Cocoa
  `#3A2320` (text) · Milk tea `#7A625D` (muted).
- **Type:** Baloo 2 (OFL) 700 for headings, 36/26/20 px. Atkinson Hyperlegible (OFL)
  400/700 for body, 17/15 px.
- **Layout:** stacked white panels on a blush page; pill-shaped day chips and slot
  pills; product rows with a round "+" that turns into a stepper; sticky full-width pill
  CTA at the bottom on phone, a summary column at 1440.
- **Review against defaults:** the references' gradient washes and identical rounded
  cards are default #4 (the SaaS card kit). Changed to flat blush with three radius
  levels (page panels 24, rows 16, controls full pill) and no shadows except the
  sticky CTA.

## C. Enamel
- **Principle:** the shop sign and the oven timer. Pickup times are the hero, set big
  like a departure board, because "when" is what customers and staff both scan for.
- **Palette:** Enamel blue `#1B45C4` (brand, actions) · Crust orange `#FF8A1F`
  (accent, selected slot) · Sky `#E3EBFF` (quiet surface) · White `#FFFFFF` · Navy ink
  `#13204A` (text) · Slate `#56627F` (muted).
- **Type:** Archivo (OFL), using its width axis. Display at 125 % width, 800, 44/30/20
  px, with tabular figures for times. Body Archivo 100 % width, 400/600, 17/15 px. One
  family, two widths.
- **Layout:** blue band header with the bakery name; times in a 3-column grid of large
  tabular numerals; products as a plain list with hairline separators and steppers;
  at 1440 a two-column split with times on the left and bread on the right.
- **Review against defaults:** a blue grid of times risked reading as a cold booking
  tool (brief says not techy). Added the crust orange for selection and a rounded
  enamel-sign radius on the header, and kept monospace out: figures use Archivo's
  tabular numbers instead.
