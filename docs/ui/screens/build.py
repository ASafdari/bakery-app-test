"""Builds the static UI mockups.

Run: python3 -I docs/ui/screens/build.py
Writes docs/ui/components.html, docs/ui/screens/<screen>.html (all states, for people)
and docs/ui/screens/states/<screen>-<nn>.html (one state per file, for screenshots and
the judge). A 200 % text state exists only as its own file, because rem sizes resolve
against the root element.

Sample content only: the bakery, people, breads and prices stand in for owner settings
and real orders. Stdlib only.
"""
import html
import pathlib
import shutil

HERE = pathlib.Path(__file__).resolve().parent
UI = HERE.parent
STATES = HERE / "states"

BAKERY = "Mill Lane Bakery"
LONG_BAKERY = "Bakkerij De Gouden Korenschoof en Banketbakkerij Van der Heijden-Smit"
PHONE = "020 555 0134"
ADDRESS = "Mill Lane 14, Amsterdam"


class S:
    """A state: label, inner html, and whether it renders at 200 % text."""
    def __init__(self, label, inner, zoom=False, narrow=False):
        self.label, self.inner, self.zoom, self.narrow = label, inner, zoom, narrow


def doc(title, body, prefix="", zoom=False):
    z = ' style="font-size:200%"' if zoom else ""
    return f"""<!doctype html>
<html lang="en"{z}><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{title} · Bakery pre-orders mockup</title>
<link rel="stylesheet" href="{prefix}../fonts/app-fonts.css">
<link rel="stylesheet" href="{prefix}../tokens.css">
<link rel="stylesheet" href="{prefix}app.css">
</head><body>
{body}
</body></html>
"""


def band(label, inner):
    return f'<section class="state"><span class="state-label">State: {html.escape(label)}</span>\n{inner}\n</section>'


def write_screen(name, title, states, extra_css=""):
    combined = [band(s.label, s.inner) for s in states if not s.zoom]
    zooms = [s.label for s in states if s.zoom]
    if zooms:
        combined.append('<p class="col" style="padding-top:var(--spacing-6);padding-bottom:var(--spacing-6)">'
                        f'200 % text states are in <code>states/{name}-NN.html</code>: {", ".join(html.escape(z) for z in zooms)}.</p>')
    (HERE / f"{name}.html").write_text(doc(title, extra_css + "\n".join(combined)), encoding="utf-8")
    for i, s in enumerate(states, 1):
        (STATES / f"{name}-{i:02d}.html").write_text(
            doc(f"{title}: {s.label}", extra_css + band(s.label, s.inner), prefix="../", zoom=s.zoom), encoding="utf-8")


def top(right='<span class="muted">Open today 07:00–18:00</span>', narrow=False, brand=BAKERY):
    return f'<header class="col{" narrow" if narrow else ""} top"><span class="brand">{brand}</span>{right}</header>'


# ---------------------------------------------------------------- order page
PRODUCTS = [
    ("Country sourdough", "Long-fermented, dark crust", "€5.20", 1),
    ("Seeded rye", "Sunflower, pumpkin, flax", "€4.80", 0),
    ("Baguette", "Baked through the morning", "€1.90", 2),
    ("Cinnamon buns, box of 4", "Cardamom sugar on top", "€6.40", 1),
    ("Spelt and honey tin loaf", "Soft, sliceable", "€4.60", 0),
]


def product(name, desc, price, qty, note=""):
    if qty:
        ctl = (f'<div class="ctl stepper"><button class="round" aria-label="One fewer {name}">−</button>'
               f'<output aria-label="{name} quantity">{qty}</output>'
               f'<button class="round" aria-label="One more {name}"{" disabled" if note else ""}>+</button></div>')
    else:
        ctl = f'<div class="ctl"><button class="round add" aria-label="Add {name}">+</button></div>'
    n = f'<p class="pnote">{note}</p>' if note else ""
    return (f'<li class="prod"><div><span class="pname">{name}</span><span class="pdesc">{desc}</span></div>'
            f'<div class="pbuy"><span class="price">{price}</span>{ctl}</div>{n}</li>')


def bread(products=PRODUCTS):
    rows = "\n".join(product(*p) for p in products)
    return f'<section class="panel"><h2>Bread</h2><ul class="products">{rows}</ul></section>'


DAYS = [("Tue", "24"), ("Wed", "25"), ("Thu", "26"), ("Fri", "27"), ("Sat", "28"), ("Sun", "29"), ("Mon", "30")]


def days(on="28", closed=("29",), late=()):
    out = []
    for d, n in DAYS:
        if n in closed or n in late:
            why = "Closed" if n in closed else "Too late"
            out.append(f'<button class="day" role="radio" aria-checked="false" disabled><span>{d}</span><b>{n}</b><i>{why}</i></button>')
        else:
            out.append(f'<button class="day" role="radio" aria-checked="{"true" if n == on else "false"}"><span>{d}</span><b>{n}</b></button>')
    return ('<section class="panel"><h2>Pickup day</h2><div class="days" role="radiogroup" aria-label="Pickup day">'
            + "".join(out) + "</div></section>")


SLOTS = [("08:00", "full"), ("08:30", "Open"), ("09:00", "2 left"), ("09:30", "on"), ("10:00", "full"),
         ("10:30", "Open"), ("11:00", "Open"), ("11:30", "1 left"), ("12:00", "Open")]


def slot(t, s):
    if s == "full":
        return f'<button class="slot" role="radio" aria-checked="false" disabled><b>{t}</b><i>Full</i></button>'
    if s == "on":
        return f'<button class="slot" role="radio" aria-checked="true"><b>{t}</b><i>Selected</i></button>'
    return f'<button class="slot" role="radio" aria-checked="false"><b>{t}</b><i>{s}</i></button>'


def times(slots=SLOTS, day="Saturday 28 November", body=None, extra=""):
    inner = body if body is not None else (
        '<div class="slots" role="radiogroup" aria-label="Pickup time">' + "".join(slot(*s) for s in slots) + "</div>")
    return f'<section class="panel"><h2>Pickup time<span class="sub">{day}</span></h2>{extra}{inner}</section>'


def details(errors=False):
    if errors:
        return ('<section class="panel"><h2>Your details</h2><div class="fields">'
                '<label class="field has-err"><span>Name</span><input class="input" aria-invalid="true" aria-describedby="en"><span class="err" id="en">Enter your name so we can find your order</span></label>'
                '<label class="field has-err"><span>Email</span><input class="input" value="ana.ruiz@" aria-invalid="true" aria-describedby="ee"><span class="err" id="ee">Enter a full email address, like ana@example.com</span></label>'
                '<label class="field"><span>Phone <small>optional</small></span><input class="input" inputmode="tel" placeholder="In case we need to reach you"></label>'
                "</div></section>")
    return ('<section class="panel"><h2>Your details</h2><div class="fields">'
            '<label class="field"><span>Name</span><input class="input" value="Ana Ruiz" autocomplete="name"></label>'
            '<label class="field"><span>Email</span><input class="input" value="ana.ruiz@example.com" autocomplete="email"><span class="hint">We send your order code and a cancel link here.</span></label>'
            '<label class="field"><span>Phone <small>optional</small></span><input class="input" inputmode="tel" placeholder="In case we need to reach you"></label>'
            '</div><p class="fine">We keep your details for 30 days after pickup. <a href="#" class="link">Privacy notice</a></p></section>')


LINES = [("1 × Country sourdough", "€5.20"), ("2 × Baguette", "€3.80"), ("1 × Cinnamon buns, box of 4", "€6.40")]


def bag(lines=LINES, total="€15.40", when="Saturday 28 November, 09:30", button=None, top_msg="",
        cutoff="Friday 27 November, 18:00"):
    li = "".join(f"<li><span>{a}</span><span>{b}</span></li>" for a, b in lines)
    btn = button if button is not None else f'<button class="btn primary cta block lg">Reserve for {when.split(", ")[-1]}</button>'
    return (f'<aside class="panel bag" aria-label="Your order"><h2><span class="slip sm"><b>Your order</b></span></h2>{top_msg}<ul class="lines">{li}</ul>'
            f'<p class="total"><span>Pay at pickup</span><b>{total}</b></p><p class="when">{when}</p>{btn}'
            f'<p class="fine">Cancel from your confirmation email until {cutoff}.</p></aside>')


def mbar(items="4 items", total="€15.40", label="Reserve for 09:30", disabled=False):
    d = " disabled" if disabled else ""
    return (f'<div class="mbar" aria-label="Order summary"><span class="sum"><span class="muted">{items}</span><b>{total}</b></span>'
            f'<button class="btn primary cta wait"{d}>{label}</button></div>')


def order_layout(left, right, bar="", brand=BAKERY):
    i = ('<div class="intro"><h1>Reserve your bread</h1><p>Pick your loaves and a pickup time. '
         'Pay when you collect.</p></div>')
    return f'{top(brand=brand)}<main class="col">{i}<div class="cols"><div class="stack">{left}</div>{right}</div></main>{bar}'


def order_states():
    full = bread() + days() + times() + details()
    st = [S("default", order_layout(full, bag(), mbar()))]
    st.append(S("validation errors (AC-006)", order_layout(
        bread() + days() + times() + details(errors=True),
        bag(top_msg='<div class="alert" role="alert"><b>Two details need fixing.</b><span>Check your name and email, then reserve again.</span></div>'),
        mbar())))
    taken = [(t, "full" if t in ("08:00", "09:30", "10:00") else ("Open" if s == "on" else s)) for t, s in SLOTS]
    st.append(S("slot taken at submit (AC-004)", order_layout(
        bread() + days() + times(slots=taken, extra='<div class="alert" role="alert"><b>09:30 just filled up.</b><span>Your bread is still in your order. Pick another time to reserve it.</span></div>') + details(),
        bag(when="Saturday 28 November", button='<button class="btn primary wait block lg" disabled>Pick a pickup time</button>'),
        mbar(label="Pick a pickup time", disabled=True))))
    st.append(S("loading times", order_layout(
        bread() + days(on="30") + times(day="Monday 30 November", body='<div class="slots" aria-busy="true" aria-label="Loading pickup times">' + '<span class="skel"></span>' * 6 + '</div><p class="hint" style="margin-top:var(--spacing-3)">Loading pickup times…</p>') + details(),
        bag(when="Monday 30 November", cutoff="Sunday 29 November, 18:00", button='<button class="btn primary wait block lg" disabled>Pick a pickup time</button>'),
        mbar(label="Pick a pickup time", disabled=True))))
    st.append(S("chosen day fully booked (AC-002)", order_layout(
        bread() + days(on="24") + times(day="Tuesday 24 November", body='<div class="empty search"><p class="display">Tuesday is full</p><p>Every pickup time is taken. Wednesday 25 still has times free.</p><button class="btn secondary">Show Wednesday</button></div>') + details(),
        bag(when="Tuesday 24 November", cutoff="Monday 23 November, 18:00", button='<button class="btn primary wait block lg" disabled>Pick a pickup time</button>'),
        mbar(label="Pick a pickup time", disabled=True))))
    st.append(S("cutoff passed for tomorrow (AC-005)", order_layout(
        bread() + days(on="25", late=("24",)).replace('<div class="days"', '<div class="alert warn" style="margin-bottom:var(--spacing-4)"><b>Orders for Tuesday closed at 18:00 today.</b><span>The first day you can still order for is Wednesday 25 November.</span></div><div class="days"', 1)
        + times(day="Wednesday 25 November", slots=[(t, "Open" if s in ("on", "full") else s) for t, s in SLOTS]) + details(),
        bag(when="Wednesday 25 November", button='<button class="btn primary wait block lg" disabled>Pick a pickup time</button>', cutoff="Tuesday 24 November, 18:00"),
        mbar(label="Pick a pickup time", disabled=True))))
    st.append(S("network error on submit", order_layout(
        full,
        bag(top_msg='<div class="alert" role="alert"><b>Your order wasn\'t sent.</b><span>Check your connection, then try again. Nothing was reserved yet.</span></div>',
            button='<button class="btn primary cta block lg">Try again</button>'),
        mbar(label="Try again"))))
    long = [("Wholemeal spelt, walnut and fig sourdough with a rosemary crust", "Large, about 1.2 kg", "€12.80", 6,
             "That's the most you can order of this loaf."),
            ("Baguette", "Baked through the morning", "€1.90", 24, "")]
    st.append(S("long names and large numbers", order_layout(
        bread(products=long) + days() + times() + details(),
        bag(lines=[("6 × Wholemeal spelt, walnut and fig sourdough with a rosemary crust", "€76.80"), ("24 × Baguette", "€45.60")], total="€122.40"),
        mbar(items="30 items", total="€122.40"), brand=LONG_BAKERY)))
    st.append(S("no bread to order yet", order_layout(
        f'<div class="empty"><p class="display">Nothing to reserve right now</p><p>The bakery hasn\'t put bread up for pre‑order yet. Call {PHONE} to order by phone.</p><a class="btn secondary" href="#">Call {PHONE}</a></div>',
        "")))
    st.append(S("200 % text", order_layout(full, bag(), mbar()), zoom=True))
    return st


# ---------------------------------------------------------- confirmation
def conf(lines, total, email="ana.ruiz@example.com", brand=BAKERY):
    li = "".join(f"<li><span>{a}</span><span>{b}</span></li>" for a, b in lines)
    return (f'{top("", narrow=True, brand=brand)}<main class="col narrow"><div class="stack">'
            '<section class="panel stack tight"><span class="badge ok">Reserved</span><div class="split"><div class="stack tight"><h1>See you Saturday at 09:30</h1>'
            f'<p class="display" style="font-size:var(--text-lg)">28\u00a0November</p><p>{ADDRESS}</p></div>'
            '<div style="padding:var(--spacing-3) var(--spacing-2)"><span class="slip lg" aria-label="Order code K 7 Q 2"><small>Order code</small><b>K7Q2</b></span></div></div>'
            f'<p>Show this code at the counter. It\'s in your email too, sent to <b class="email">{email.replace("@", "@<wbr>")}</b>.</p></section>'
            f'<section class="panel"><h2>Your order</h2><ul class="lines">{li}</ul><p class="total"><span>Pay at pickup</span><b>{total}</b></p></section>'
            '<section class="panel accent"><p>Need to cancel? Use the link in your email before <b>Friday 27\u00a0November, 18:00</b>.</p></section>'
            '<div class="actions"><a class="btn secondary" href="#">Order more bread</a></div>'
            '</div></main>')


MANY = LINES + [("3 × Seeded rye", "€14.40"), ("2 × Spelt and honey tin loaf", "€9.20"), ("1 × Stollen", "€14.00")]
LONGLINES = [("120 × Wholemeal spelt, walnut and fig sourdough with a rosemary crust", "€1,536.00"), ("48 × Baguette", "€91.20")]


def confirmation_states():
    return [S("default (AC-003)", conf(LINES, "€15.40")), S("many items", conf(MANY, "€53.00")),
            S("long names and large numbers", conf(LONGLINES, "€1,627.20", email="anastasia.ruiz-van-den-berg@example-bakery-customers.com", brand=LONG_BAKERY)),
            S("200 % text", conf(LINES, "€15.40"), zoom=True)]


# ---------------------------------------------------------- cancel
def cancel_wrap(inner, brand=BAKERY):
    return f'{top("", narrow=True, brand=brand)}<main class="col narrow"><section class="panel stack">{inner}</section></main>'


SLIPDATE = ('<div><span class="slip"><small>Order code</small><b>K7Q2</b></span></div>'
            '<p class="display" style="font-size:var(--text-xl)">Saturday 28\u00a0November, 09:30</p>')


def cancel_confirm(lines=LINES, total="€15.40", brand=BAKERY):
    li = "".join(f"<li><span>{a}</span><span>{b}</span></li>" for a, b in lines)
    return cancel_wrap(f'<h1>Cancel your order?</h1>{SLIPDATE}<ul class="lines">{li}</ul><p class="total"><span>Pay at pickup</span><b>{total}</b></p>'
                       '<p>You can cancel online until Friday 27\u00a0November, 18:00. Your pickup time goes back to other customers.</p>'
                       '<div class="actions"><button class="btn danger">Cancel order</button><a class="btn quiet" href="#">Keep my order</a></div>', brand)


def cancel_states():
    return [
        S("confirm (AC-009)", cancel_confirm()),
        S("cancelled", cancel_wrap(f'<h1>Your order is cancelled</h1>{SLIPDATE}<p>That pickup time is free for someone else. There\'s nothing to pay.</p>'
                                   '<div class="actions"><a class="btn primary" href="#">Order again</a></div>')),
        S("past the cutoff", cancel_wrap(f'<h1>It\'s too late to cancel online</h1>{SLIPDATE}<p>Online cancelling closed on Friday 27\u00a0November at 18:00. '
                                         f'Call the bakery with your order code and we\'ll sort it out.</p><div class="actions"><a class="btn primary" href="#">Call {PHONE}</a></div>')),
        S("link not valid", cancel_wrap('<h1>This link doesn\'t work</h1><p>Your email app may have broken the link. Open it again from your confirmation email, or call the bakery.</p>'
                                        f'<div class="actions"><a class="btn primary" href="#">Call {PHONE}</a><a class="btn quiet" href="#">Go to the order page</a></div>')),
        S("long names and large numbers", cancel_confirm(LONGLINES, "€1,627.20", LONG_BAKERY)),
        S("200 % text", cancel_confirm(), zoom=True),
    ]


# ---------------------------------------------------------- email
def mail(lines, total, name="Ana", brand=BAKERY, fallback=False):
    li = "".join(f"<li><span>{a}</span><span>{b}</span></li>" for a, b in lines)
    fb = "padding-top:var(--spacing-6)" + (";font-family:sans-serif;--font-display:sans-serif" if fallback else "")
    flat = ' style="transform:none;box-shadow:none"' if fallback else ""
    return (f'<main class="col narrow" style="{fb}"><div class="panel stack">'
            f'<p class="brand" style="color:var(--color-text)">{brand}</p><h1>Your bread is reserved</h1>'
            f'<p>Hi {name}, your order will be ready at the counter.</p>'
            '<div class="split"><p class="display" style="font-size:var(--text-xl)">Saturday 28\u00a0November<br><span style="font-size:var(--text-3xl)">09:30</span></p>'
            f'<div style="padding:var(--spacing-2)"><span class="slip"{flat}><small>Show at the counter</small><b>K7Q2</b></span></div></div>'
            f'<ul class="lines">{li}</ul><p class="total"><span>Pay at pickup</span><b>{total}</b></p>'
            f'<p>{ADDRESS}. Questions? Call <a class="link" href="#">{PHONE}</a>.</p>'
            '<p>Plans changed? <a class="link" href="#">Cancel this order</a> by Friday 27\u00a0November, 18:00.</p>'
            '</div><p class="fine">You got this email because you placed a pre\u2011order. <a class="link" href="#">Privacy notice</a></p></main>')


def inbox():
    return ('<main class="col narrow" style="padding-top:var(--spacing-6)"><div class="panel"><ul class="list">'
            f'<li class="li"><span class="t">{BAKERY}</span><span class="d"><b style="color:var(--color-text)">Your bread is reserved: Sat 28 Nov, 09:30</b>'
            '<span>Order K7Q2 · 1 sourdough, 2 baguettes, 1 box of cinnamon buns · pay €15.40 at pickup</span></span><span class="a muted">09:14</span></li>'
            '<li class="li"><span class="t">Another sender</span><span class="d">An unrelated message</span><span class="a muted">08:02</span></li>'
            '</ul></div></main>')


def email_states():
    return [S("inbox row: subject and preview", inbox()), S("default (AC-007)", mail(LINES, "€15.40")),
            S("many items", mail(MANY, "€53.00")),
            S("long names and large numbers", mail(LONGLINES, "€1,627.20", name="Anastasia-Wilhelmina", brand=LONG_BAKERY)),
            S("email client without web fonts", mail(LINES, "€15.40", fallback=True)),
            S("200 % text", mail(LINES, "€15.40"), zoom=True)]


# ------------------------------------------------------------------ counter
ORDERS = [
    ("Ana Ruiz", "K7Q2", "1 sourdough, 2 baguette, 1 cinnamon box", "€15.40"),
    ("Tom Becker", "P3WD", "2 seeded rye", "€9.60"),
    ("Sara Okafor", "M8LA", "1 spelt and honey loaf, 4 baguette", "€12.20"),
    ("Jo Park", "R2NE", "1 baguette", "€1.90"),
]


def crow(name, code, items, total, action=None, next_=False):
    act = action if action is not None else (
        f'<button class="btn {"success" if next_ else "success-line"}" aria-label="Mark {name} collected">Mark collected</button>')
    return (f'<li class="crow"><div class="cwho"><span class="cname">{name}</span><span class="ccode num">{code}</span></div>'
            f'<span class="citems">{items}</span><span class="ctotal num">{total}</span>{act}</li>')


PASSED = ('<div class="cact"><button class="btn quiet">No-show</button>'
          '<button class="btn success-line">Mark collected</button></div>')


def cslot(time, orders, note="", next_=False, passed=False, offline=False):
    if offline:
        orders = [(*o, '<button class="btn" disabled>Mark collected</button>') for o in orders]
    if passed:
        orders = [(*o, PASSED) for o in orders]
    rows = "".join(crow(*o, next_=next_ and k == 0) for k, o in enumerate(orders))
    tag = '<span class="badge brand">Next</span>' if next_ else ""
    return (f'<section class="cslot{" is-next" if next_ else ""}"><h2 class="chead"><span class="ctime num">{time}</span>{tag}'
            f'<span class="ccount">{note or f"{len(orders)} to collect"}</span></h2><ul class="crows">{rows}</ul></section>')


def counter_shell(main, counts=(4, 1, 0), tab="upcoming", live="Live · updated 09:12", off=False, overlay="", brand=BAKERY, query=""):
    cur = {k: (' aria-current="page"' if k == tab else "") for k in ("upcoming", "collected", "noshow")}
    clear = '<button class="btn ghost reveal" type="button">Clear</button>' if query else ""
    status = f'<span class="live{" off" if off else ""}"><span class="dot"></span>{live}</span>'
    return (f'<div class="chdr"><header class="col top"><span class="brand">{brand}</span>{status}</header>'
            f'<div class="col cbar"><div class="pw"><input class="input" aria-label="Find an order" placeholder="Name or code" value="{query}">{clear}</div>'
            f'<nav class="nav" aria-label="Lists"><a href="#"{cur["upcoming"]}>To collect <span class="n">{counts[0]}</span></a>'
            f'<a href="#"{cur["collected"]}>Collected <span class="n">{counts[1]}</span></a><a href="#"{cur["noshow"]}>No-show <span class="n">{counts[2]}</span></a></nav></div></div>'
            f'<main class="col cwrap">{main}</main>{overlay}')


def counter_states():
    busy = [(f"Customer {i:02d}", f"Q{i:02d}X", "1 sourdough", "€5.20") for i in range(1, 16)]
    busy[0] = ("Oluwaseun Adebayo-Fitzgerald", "Z9KC", "2 wholemeal spelt, walnut and fig sourdough, 6 baguette, 2 cinnamon box", "€49.80")
    default = cslot("09:30", ORDERS[:2], next_=True) + cslot("10:00", ORDERS[2:3]) + cslot("10:30", ORDERS[3:])
    done = lambda name, code, items, total, at: crow(name, code, items, total, f'<div class="cact"><span class="muted">at {at}</span><button class="btn secondary">Undo</button></div>')
    return [
        S("default: today by slot (AC-010)", counter_shell(default)),
        S("busy slot: 15 orders, long names", counter_shell(cslot("09:30", busy, next_=True), counts=(15, 3, 0), brand=LONG_BAKERY)),
        S("search results (AC-012)", counter_shell('<p class="cnote">2 orders match “ana”</p>' + cslot("09:30", ORDERS[:1], "1 match", True) + cslot("11:00", [("Anaïs Martin", "T6PB", "1 seeded rye", "€4.80")], "1 match"), query="ana")),
        S("search: no match", counter_shell('<div class="empty search"><p class="display">No order matches “K7Q9”</p><p>Check the code in the customer\'s email, or search by their name.</p><button class="btn secondary">Clear search</button></div>', query="K7Q9")),
        S("saving and save failed (QS-003, QS-005)", counter_shell(
            '<section class="cslot is-next"><h2 class="chead"><span class="ctime num">09:30</span><span class="badge brand">Next</span><span class="ccount">2 to collect</span></h2><ul class="crows">'
            + crow(*ORDERS[0], action='<button class="btn busy" aria-busy="true">Saving…</button>')
            + crow(*ORDERS[1], action='<div class="cfail"><span class="err">Not saved: no connection</span><button class="btn secondary">Try again</button></div>')
            + "</ul></section>" + cslot("10:00", ORDERS[2:3]) + cslot("10:30", ORDERS[3:]), live="Offline · last update 09:31", off=True)),
        S("just collected, with undo (AC-013, AC-014)", counter_shell(
            cslot("09:30", ORDERS[1:2], "1 to collect", True) + cslot("10:00", ORDERS[2:3]) + cslot("10:30", ORDERS[3:]), counts=(3, 2, 0), live="Live · updated 09:41",
            overlay='<div class="toastbar"><div class="toast" role="status"><span>Ana Ruiz collected</span><button class="btn secondary">Undo</button></div></div>')),
        S("collected list", counter_shell(
            '<section class="cslot"><h2 class="chead"><span class="ctime">Collected today</span><span class="ccount">2 so far</span></h2><ul class="crows">'
            + done("Ana Ruiz", "K7Q2", "1 sourdough, 2 baguette, 1 cinnamon box", "€15.40", "09:41")
            + done("Lena Vogel", "H4TR", "1 seeded rye", "€4.80", "08:12") + "</ul></section>", counts=(3, 2, 0), tab="collected", live="Live · updated 09:42")),
        S("no-show list (AC-015)", counter_shell(
            '<section class="cslot"><h2 class="chead"><span class="ctime">No-show today</span><span class="ccount">2 orders</span></h2><ul class="crows">'
            + done("Tom Becker", "P3WD", "2 seeded rye", "€9.60", "10:41")
            + done("Sara Okafor", "M8LA", "1 spelt and honey loaf, 4 baguette", "€12.20", "10:42") + "</ul></section>", counts=(1, 2, 2), tab="noshow", live="Live · updated 10:45")),
        S("times passed: mark one no-show or all (AC-015)", counter_shell(
            '<div class="actions"><button class="btn secondary">Mark all 3 no-show</button></div>'
            + cslot("09:30", ORDERS[1:2], "time passed", passed=True) + cslot("10:00", ORDERS[2:3], "time passed", passed=True)
            + cslot("10:30", ORDERS[3:], "time passed", passed=True), counts=(3, 1, 0), live="Live · updated 12:05")),
        S("confirm all no-shows (AC-015)", counter_shell(
            '<div class="actions"><button class="btn secondary">Mark all 3 no-show</button></div>'
            + cslot("09:30", ORDERS[1:2], "time passed", passed=True) + cslot("10:00", ORDERS[2:3], "time passed", passed=True)
            + cslot("10:30", ORDERS[3:], "time passed", passed=True), counts=(3, 1, 0), live="Live · updated 12:05",
            overlay='<div class="overlay"><div class="dialog" role="dialog" aria-labelledby="ns"><h2 id="ns">Mark 3 orders as no-show?</h2>'
            '<p>Their pickup times have passed: Tom Becker 09:30, Sara Okafor 10:00, Jo Park 10:30. You can undo this today.</p>'
            '<div class="actions"><button class="btn secondary">Not yet</button><button class="btn primary">Mark 3 no-show</button></div></div></div>')),
        S("empty day", counter_shell('<div class="empty"><p class="display">No pickups yet on Saturday 28 November</p><p>New orders appear here by themselves within a few seconds.</p></div>', counts=(0, 0, 0))),
        S("offline (QS-005)", counter_shell(
            '<div class="alert warn" role="status"><b>No connection since 09:12.</b><span>This list may be out of date. You can mark orders again when the connection is back.</span></div>'
            + cslot("09:30", ORDERS[:2], offline=True) + cslot("10:00", ORDERS[2:3], offline=True) + cslot("10:30", ORDERS[3:], offline=True), live="Offline · last update 09:12", off=True)),
        S("200 % text", counter_shell(cslot("09:30", ORDERS[:2], next_=True)), zoom=True),
    ]


ADMIN_CSS = """<style>
.li.hr{grid-template-columns:8rem auto minmax(0,1fr);max-width:36rem}
.li.hr .a{grid-row:auto;grid-column:2;justify-content:flex-start}
.li.hr .d{grid-column:3}
@container (max-width:30rem){.li.hr{grid-template-columns:minmax(0,1fr) auto}.li.hr .d{grid-column:1/-1}.li.hr .a{grid-column:2;grid-row:1}}
</style>"""

COUNTER_CSS = """<style>
.chdr{background:var(--color-surface)}
.live{display:inline-flex;align-items:center;gap:var(--spacing-2);font-weight:var(--font-weight-bold);color:var(--color-success)}
.live .dot{width:var(--spacing-3);height:var(--spacing-3);border-radius:var(--radius-pill);background:var(--color-success)}
.live.off{color:var(--color-warn)}.live.off .dot{background:var(--color-warn)}
.cbar{display:grid;gap:var(--spacing-3);padding-bottom:var(--spacing-1)}
.cbar .nav a{background:var(--color-quiet)}
.cbar .nav a[aria-current="page"]{background:var(--color-brand)}
.cwrap{display:grid;gap:var(--spacing-6);padding-top:var(--spacing-6)}
.cwrap>*{min-width:0}
.chead{display:flex;flex-wrap:wrap;align-items:center;gap:var(--spacing-2) var(--spacing-3);margin-bottom:var(--spacing-3)}
.ctime{font-size:var(--text-4xl);line-height:1}
.ccount{font:var(--font-weight-bold) var(--text-base)/var(--leading-body) var(--font-body);color:var(--color-muted)}
.crows{list-style:none;padding:0 var(--spacing-4);background:var(--color-surface);border-radius:var(--radius-lg)}
.cslot.is-next .crows{box-shadow:inset 0 0 0 var(--border-base) var(--color-brand)}
.crow{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:0 var(--spacing-4);align-items:center;padding:var(--spacing-2) 0}
.crow+.crow{border-top:var(--border-thin) solid var(--color-line)}
.cwho{display:flex;flex-wrap:wrap;align-items:baseline;gap:0 var(--spacing-3);min-width:0}
.cname{font:var(--font-weight-bold) var(--text-xl)/var(--leading-tight) var(--font-display);overflow-wrap:anywhere}
.ccode{font-weight:var(--font-weight-bold);color:var(--color-brand)}
.citems{grid-column:1;color:var(--color-text)}
.ctotal{grid-column:1;font-weight:var(--font-weight-bold)}
.crow>.btn,.crow>.cfail,.crow>.cact{grid-column:2;grid-row:1/span 3}
.cact{display:flex;align-items:center;gap:var(--spacing-3)}
.cfail{display:grid;justify-items:end;gap:var(--spacing-1)}
.cnote{font-weight:var(--font-weight-bold)}
.state:has(.toastbar) .cwrap{padding-bottom:calc(var(--spacing-16) * 2)}
.chdr{container-type:inline-size}
.cslot{max-width:calc(var(--size-list) + var(--spacing-16) * 3)}
@media (max-width:599px){
 .crow>.btn,.crow>.cfail,.crow>.cact{grid-column:1/-1;grid-row:auto}
 .crow>.btn,.cfail,.cfail .btn{width:100%}
 .cfail{justify-items:start}
}
@media (min-width:600px){
 .crow{grid-template-columns:minmax(0,1fr) auto auto}
 .cwho{grid-column:1}.citems{grid-column:1}.ctotal{grid-column:2;grid-row:1/span 2}
 .crow>.btn,.crow>.cfail,.crow>.cact{grid-column:3;grid-row:1/span 2}
 .crow .btn{min-width:calc(var(--spacing-16) * 2 + var(--spacing-8))}
}
@container (min-width:60rem){
 .cbar{grid-template-columns:minmax(0,22rem) 1fr;align-items:start}
}
</style>"""


# ------------------------------------------------------------------ sign-in
def form(who, state="default", brand=BAKERY, note="staff"):
    alert, cls, val, dis, btn = "", "", "", "", '<button class="btn primary block lg">Sign in</button>'
    if state == "wrong":
        fix = "Ask the owner for the shop password." if note == "staff" else "Check it and try again."
        alert = f'<div class="alert" role="alert"><b>That password didn\'t work.</b><span>{fix}</span></div>'
        cls, val = " has-err", "secret12"
    if state == "throttled":
        alert = '<div class="alert warn" role="alert"><b>Too many tries.</b><span>You can try again at 10:42.</span></div>'
        dis = " disabled"
        btn = '<button class="btn primary block lg" disabled>Try again at 10:42</button>'
    if state == "focus":
        cls = ""
    if state == "busy":
        val, dis = "secret12", " disabled"
        btn = '<button class="btn primary block lg" aria-busy="true">Signing in…</button>'
    focus = " is-focus" if state == "focus" else ""
    reveal = f'<button class="btn ghost reveal" type="button"{dis}>Show</button>'
    foot = ('<p class="hint">This tablet stays signed in for 30 days.</p>' if note == "staff"
            else '<p class="hint">Sign out when you use a shared device.</p>')
    return (f'<main class="col narrow center" style="padding-top:var(--spacing-8)"><section class="panel stack">'
            f'<div><span class="slip"><small>{brand}</small><b style="font-size:var(--text-2xl);letter-spacing:0">{who[0]}</b></span></div><h1>{who[1]}</h1>{alert}'
            f'<label class="field{cls}"><span>Password</span><span class="pw"><input class="input{focus}" type="password" value="{val}"{dis}>{reveal}</span></label>'
            f'{btn}{foot}</section></main>')


def sign_in_states():
    staff = ("Counter", "Sign in to start the day")
    return [S("staff, default (AC-016)", form(staff, note="staff")), S("password field focused", form(staff, "focus", note="staff")),
            S("signing in", form(staff, "busy", note="staff")), S("wrong password", form(staff, "wrong", note="staff")),
            S("throttled (QS-006)", form(staff, "throttled", note="staff")), S("owner (AC-023)", form(("Owner", "Sign in to manage the shop"), note="owner")),
            S("owner, wrong password", form(("Owner", "Sign in to manage the shop"), "wrong", note="owner")),
            S("owner, throttled (QS-006)", form(("Owner", "Sign in to manage the shop"), "throttled", note="owner")),
            S("long bakery name", form(staff, brand=LONG_BAKERY, note="staff")), S("200 % text", form(staff, note="staff"), zoom=True)]


# ------------------------------------------------------------------ admin
NAV = [("products", "Bread"), ("hours", "Hours and slots"), ("closed", "Closed dates"), ("orders", "Orders"), ("settings", "Bakery details"), ("staff", "Staff devices")]


def admin_shell(current, main, overlay="", brand=BAKERY):
    nav = "".join(f'<a href="#"{" aria-current=page" if k == current else ""}>{v}</a>' for k, v in NAV)
    return (f'{top("<a class=\'link\' href=\'#\'>Sign out</a>", brand=brand)}<nav class="col nav" aria-label="Admin">{nav}</nav>'
            f'<main class="col">{main}</main>{overlay}')


def prow(n, price, most, on=True):
    b = '<span class="badge ok">On sale</span>' if on else '<span class="badge off">Hidden</span>'
    return (f'<li class="li"><span class="t">{n}</span><span class="d"><span class="num">{price} · up to {most} per order</span></span>'
            f'<span class="a">{b}<button class="btn secondary">Edit</button></span></li>')


def products_panel(rows, brand=BAKERY):
    return admin_shell("products", '<div class="intro"><h1>Bread</h1><p>What customers can reserve. Hidden bread stays on orders already placed.</p></div>'
                       f'<section class="panel listp"><div class="row" style="justify-content:space-between;margin-bottom:var(--spacing-2)"><h2>{len(rows)} products</h2><button class="btn primary">Add bread</button></div>'
                       f'<ul class="list">{"".join(rows)}</ul></section>', brand=brand)


def admin_states():
    rows = [prow("Country sourdough", "€5.20", 6), prow("Seeded rye", "€4.80", 6), prow("Baguette", "€1.90", 24), prow("Stollen", "€14.00", 2, on=False)]
    long_rows = [prow("Wholemeal spelt, walnut and fig sourdough with a rosemary crust", "€1,234.50", 120), prow("Baguette", "€1.90", 240)]
    edit = admin_shell("products", '<div class="intro"><h1>Edit Seeded rye</h1></div><div class="cols"><section class="panel"><div class="fields">'
                       '<label class="field"><span>Name</span><input class="input" value="Seeded rye"></label>'
                       '<label class="field"><span>Description <small>optional</small></span><input class="input" value="Sunflower, pumpkin, flax"></label>'
                       '<label class="field has-err"><span>Price in €</span><input class="input" value="4,8O" aria-invalid="true" aria-describedby="pe"><span class="err" id="pe">Use digits with a comma or dot, like 4,80</span></label>'
                       '<label class="field"><span>Most per order</span><input class="input" value="6" inputmode="numeric"></label>'
                       '<label class="check"><input type="checkbox" checked> On sale to customers</label>'
                       '<div class="actions"><button class="btn primary">Save bread</button><a class="btn secondary" href="#">Cancel</a></div>'
                       '</div></section><aside class="panel"><h2>Old orders don\'t change</h2><p class="muted">Orders already placed keep the name and price they had when the customer ordered.</p></aside></div>')
    week = [("Monday", "07:00", "14:00"), ("Tuesday", "07:00", "18:00"), ("Wednesday", "07:00", "18:00"), ("Thursday", "07:00", "18:00"),
            ("Friday", "07:00", "18:00"), ("Saturday", "08:00", "13:00"), ("Sunday", "", "")]
    wrows = "".join(
        f'<li class="li hr"><span class="t">{d}</span><span class="a"><label class="check"><input type="checkbox"{" checked" if a else ""}> Open</label></span><span class="d">'
        + (f'<span class="time"><input class="input" value="{a}" aria-label="{d} opens"><span>to</span><input class="input" value="{b}" aria-label="{d} closes"></span>' if a else '<span>Closed all day</span>')
        + '</span></li>' for d, a, b in week)
    hours = admin_shell("hours", '<div class="intro"><h1>Hours and slots</h1><p>Customers see slots inside these hours, up to 7 days ahead.</p></div>'
                        f'<div class="cols"><section class="panel"><h2>Opening hours</h2><ul class="list">{wrows}</ul></section>'
                        '<aside class="panel"><h2>Slots</h2><div class="fields">'
                        '<label class="field"><span>Slot length</span><select class="select"><option>30 minutes</option></select></label>'
                        '<label class="field"><span>Orders per slot</span><input class="input" value="15" inputmode="numeric"><span class="hint">Lowering this never cancels orders already placed.</span></label>'
                        '<label class="field"><span>Order by, the day before</span><input class="input" value="18:00"></label>'
                        '</div></aside></div><div class="actions" style="margin-top:var(--spacing-6)"><button class="btn primary">Save hours and slots</button></div>')
    closed_page = ('<div class="intro"><h1>Closed dates</h1><p>No slots are offered on these dates.</p></div><div class="cols"><section class="panel">'
                   '<h2>Coming up</h2><ul class="list"><li class="li"><span class="t">Friday 25 December</span><span class="d">Christmas Day</span><span class="a"><button class="btn secondary">Reopen</button></span></li>'
                   '<li class="li"><span class="t">Saturday 26 December</span><span class="d"><span class="badge warn">2 orders to contact</span></span><span class="a"><button class="btn secondary">Reopen</button></span></li></ul>'
                   '<div class="alert warn" style="margin-top:var(--spacing-4)"><b>2 orders on Saturday 26 December are still reserved.</b><span>Let these customers know, or reopen the date:</span>'
                   '<span>Ana Ruiz · ana.ruiz@example.com · 06 1234 5678</span><span>Tom Becker · tom.b@example.com</span></div>'
                   '</section><aside class="panel"><h2>Close a date</h2><div class="fields"><label class="field"><span>Date</span><input class="input" value="31-12-2026"></label>'
                   '<label class="field"><span>Note for you <small>optional</small></span><input class="input" placeholder="New Year\'s Eve"></label><button class="btn primary block">Close this date</button></div></aside></div>')
    closed = admin_shell("closed", closed_page)
    def orow(n, c, w, b, extra="", erase=True):
        e = '<button class="link">Erase details</button>' if erase else ""
        return (f'<li class="li"><span class="t">{n} <span class="num" style="color:var(--color-brand)">{c}</span></span>'
                f'<span class="d"><span class="num">{w}</span>{extra}</span><span class="a">{b}{e}</span></li>')

    orders_page = ('<div class="intro"><h1>Orders</h1></div><section class="panel listp"><label class="field" style="max-width:var(--size-measure);margin-bottom:var(--spacing-4)"><span>Find orders</span><input class="input" placeholder="Name, email, phone or code"></label>'
                   '<ul class="list">'
                   + orow("Ana Ruiz", "K7Q2", "Sat 28 Nov, 09:30 · €15.40", '<span class="badge">Reserved</span>')
                   + orow("Tom Becker", "P3WD", "Sat 28 Nov, 09:30 · €9.60", '<span class="badge danger">Email not sent</span>', '<span>Call 06 9876 5432 and give the code P3WD</span>')
                   + orow("Lena Vogel", "H4TR", "Tue 24 Nov, 08:00 · €4.80", '<span class="badge ok">Collected</span>')
                   + orow("Details erased", "C1MX", "Mon 23 Nov, 10:30 · €6.40", '<span class="badge off">No-show</span>', erase=False)
                   + '</ul></section>')
    orders = admin_shell("orders", orders_page)
    erase = admin_shell("orders", orders_page, overlay='<div class="overlay"><div class="dialog" role="dialog" aria-labelledby="er"><h2 id="er">Erase Ana Ruiz\'s details?</h2>'
                        '<p>This removes the name, email and phone from 3 orders. The orders and totals stay for your records. You can\'t undo this.</p>'
                        '<div class="actions"><button class="btn secondary">Keep details</button><button class="btn danger">Erase details</button></div></div></div>')
    reopen = admin_shell("closed", closed_page, overlay='<div class="overlay"><div class="dialog" role="dialog" aria-labelledby="ro"><h2 id="ro">Reopen Saturday 26 December?</h2>'
                         '<p>Customers can book slots on this date again. The 2 orders already placed stay as they are.</p>'
                         '<div class="actions"><button class="btn secondary">Keep closed</button><button class="btn primary">Reopen date</button></div></div></div>')

    def settings(brand=BAKERY, err=True):
        e = ('<div class="alert" role="alert" style="margin-bottom:var(--spacing-5)"><b>Details weren\'t saved.</b><span>The connection dropped. Your changes are still here. Save again.</span></div>' if err else "")
        return admin_shell("settings", '<div class="intro"><h1>Bakery details</h1><p>Shown on the order page, in emails and on the cancel page.</p></div><section class="panel listp">'
                           f'{e}<div class="fields">'
                           f'<label class="field"><span>Bakery name</span><input class="input" value="{brand}"></label>'
                           f'<label class="field"><span>Address</span><input class="input" value="{ADDRESS}"></label>'
                           f'<label class="field"><span>Phone</span><input class="input" value="{PHONE}"></label>'
                           '<label class="field"><span>Send emails from</span><input class="input" value="orders@example.com"></label>'
                           '<label class="field"><span>Time zone</span><select class="select"><option>Europe/Amsterdam</option></select></label>'
                           '<label class="field"><span>Date format</span><select class="select"><option>Saturday 28 November</option></select></label>'
                           '<label class="field"><span>Time format</span><select class="select"><option>24-hour (09:30)</option></select></label>'
                           '<label class="field"><span>Price format</span><select class="select"><option>€4.80</option></select></label>'
                           '<label class="field"><span>Privacy notice</span><textarea class="input">We use your name, email and phone only to prepare and hand over your order. We delete them 30 days after pickup.</textarea></label>'
                           '</div><div class="savebar"><button class="btn primary">Save details</button></div></section>', brand=brand)
    staff_page = ('<div class="intro"><h1>Staff devices</h1><p>The counter stays signed in for 30 days after each sign-in.</p></div>'
                  '<section class="panel listp"><ul class="list"><li class="li"><span class="t">2 devices signed in</span><span class="d">Last sign-in today at 06:52</span>'
                  '<span class="a"><button class="btn secondary">Sign out all</button></span></li></ul></section>')
    staff = admin_shell("staff", staff_page, overlay='<div class="overlay"><div class="dialog" role="dialog" aria-labelledby="so"><h2 id="so">Sign out every staff device?</h2>'
                        '<p>2 devices are signed in. Each one needs the shop password to sign in again.</p>'
                        '<div class="actions"><button class="btn secondary">Keep signed in</button><button class="btn danger">Sign out 2 devices</button></div></div></div>')
    empty = admin_shell("products", '<div class="intro"><h1>Bread</h1></div><div class="empty listp"><p class="display">No bread on sale yet</p>'
                        '<p>Add your first loaf and customers can start reserving it.</p><button class="btn primary">Add bread</button></div>')
    return [S("bread list (AC-020)", products_panel(rows)), S("edit bread, validation error", edit), S("bread, empty", empty),
            S("hours and slots (AC-021, AC-022)", hours), S("closed dates with affected orders (AC-024)", closed),
            S("reopen a date with orders", reopen),
            S("orders with email not sent (AC-008)", orders), S("erase customer details (AC-030)", erase),
            S("bakery details, save error (AC-026)", settings()), S("sign out staff devices (AC-025)", staff),
            S("long names and large numbers", products_panel(long_rows, brand=LONG_BAKERY)),
            S("orders, long names and large numbers", admin_shell("orders", '<div class="intro"><h1>Orders</h1></div><section class="panel listp"><ul class="list">'
              + orow("Anastasia-Wilhelmina Ruiz van den Berg-Oosterhuis", "K7Q2", "Sat 28 Nov, 09:30 · €1,627.20", '<span class="badge danger">Email not sent</span>', '<span>Call 06 9876 5432 and give the code K7Q2</span>')
              + '</ul></section>', brand=LONG_BAKERY)),
            S("200 % text", products_panel(rows), zoom=True)]


# ------------------------------------------------------------------ components
def components():
    b = ('<div class="row"><button class="btn primary">Reserve for 09:30</button><button class="btn primary is-hover">Hover</button>'
         '<button class="btn primary is-focus">Focus</button><button class="btn primary" disabled>Disabled</button></div>'
         '<div class="row"><button class="btn secondary">Keep my order</button><button class="btn secondary is-hover">Hover</button>'
         '<button class="btn ghost">Show</button><button class="btn ghost is-hover">Hover</button></div>'
         '<div class="row"><button class="btn danger">Cancel my order</button><button class="btn success">Mark collected</button><button class="btn success-line">Mark collected</button>'
         '<button class="btn busy">Saving…</button><button class="btn danger" disabled>Disabled</button></div>')
    inputs = ('<div class="fields"><label class="field"><span>Name</span><input class="input" placeholder="Your name"></label>'
              '<label class="field"><span>Focus</span><input class="input is-focus" value="Ana"></label>'
              '<label class="field has-err"><span>Email</span><input class="input" value="ana.ruiz@" aria-invalid="true"><span class="err">Enter a full email address, like ana@example.com</span></label>'
              '<label class="field"><span>Disabled</span><input class="input" value="Locked" disabled></label>'
              '<label class="field"><span>Password</span><span class="pw"><input class="input" type="password" value="secret12"><button class="btn ghost reveal" type="button">Show</button></span></label>'
              '<label class="field"><span>Slot length</span><select class="select"><option>30 minutes</option></select></label>'
              '<label class="field has-err"><span>Select, error</span><select class="select"><option>Choose…</option></select><span class="err">Choose a slot length</span></label></div>')
    rows = ('<section class="panel"><h2>List rows</h2><ul class="products">' + product(*PRODUCTS[0]) + product(*PRODUCTS[1]) +
            product("Baguette", "Baked through the morning", "€1.90", 24, "That's the most you can order of this loaf.") + "</ul></section>")
    msgs = ('<div class="stack"><div class="toast" role="status"><span>Ana Ruiz collected</span><button class="link">Undo</button></div>'
            '<div class="alert" role="alert"><b>09:30 just filled up.</b><span>Pick another time to reserve your bread.</span></div>'
            '<div class="alert warn"><b>No connection since 09:12.</b><span>Marks can\'t be saved right now.</span></div>'
            '<div class="alert ok"><b>Hours saved.</b><span>Customers see the new slots now.</span></div>'
            '<div class="empty search"><p class="display">No order matches “K7Q9”</p><p>Search by name instead.</p></div>'
            '<div class="row"><span class="badge">Reserved</span><span class="badge ok">Collected</span><span class="badge warn">2 orders to contact</span><span class="badge danger">Email not sent</span><span class="badge off">Hidden</span><span class="badge brand">Next</span></div></div>')
    nav = '<nav class="nav" aria-label="Admin"><a href="#" aria-current="page">Bread</a><a href="#" class="is-hover">Hours and slots</a><a href="#">Orders</a></nav>'
    slip = '<div class="row" style="gap:var(--spacing-8)"><span class="slip"><small>Order code</small><b>K7Q2</b></span><span class="slip sm"><b>Counter</b></span></div>'
    dialog = ('<div style="position:relative;min-height:calc(var(--spacing-16) * 4)"><div class="overlay" style="inset:0"><div class="dialog" role="dialog" aria-labelledby="d1"><h2 id="d1">Cancel your order?</h2><p>Your 09:30 pickup goes back to other customers.</p>'
              '<div class="actions"><button class="btn secondary">Keep my order</button><button class="btn danger">Cancel my order</button></div></div></div></div>')
    body = (top() + '<main class="col"><div class="intro"><h1>Components</h1><p>Every state the screens use.</p></div><div class="stack">'
            f'<section class="panel"><h2>Order slip</h2>{slip}</section>'
            f'<section class="panel"><h2>Buttons</h2><div class="stack">{b}</div></section>'
            '<section class="panel"><h2>Steppers</h2><div class="row"><div class="stepper"><button class="round">−</button><output>2</output><button class="round">+</button></div>'
            '<button class="round add">+</button><button class="round is-focus">+</button><div class="stepper"><button class="round">−</button><output>24</output><button class="round" disabled>+</button></div></div></section>'
            f'<section class="panel"><h2>Inputs and selects</h2>{inputs}</section>{days()}{times()}{rows}'
            f'<section class="panel"><h2>Navigation</h2>{nav}</section><section class="panel"><h2>Messages</h2>{msgs}</section>'
            f'<section class="panel"><h2>Dialog</h2>{dialog}</section></div></main>')
    return doc("Components", body, prefix="screens/")


def main():
    if STATES.exists():
        shutil.rmtree(STATES)
    STATES.mkdir()
    write_screen("order", "Order", order_states())
    write_screen("confirmation", "Confirmation", confirmation_states())
    write_screen("cancel", "Cancel", cancel_states())
    write_screen("email", "Email", email_states())
    write_screen("counter", "Counter", counter_states(), COUNTER_CSS)
    write_screen("sign-in", "Sign-in", sign_in_states())
    write_screen("admin", "Admin", admin_states(), ADMIN_CSS)
    (UI / "components.html").write_text(components(), encoding="utf-8")


if __name__ == "__main__":
    main()
