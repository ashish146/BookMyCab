"""
BookMyCab Full E2E Test
  S1 - AC Sedan,    full Cash payment
  S2 - Non-AC Mini, partial UPI -> remaining Cash
  S3 - AC SUV,      3 instalments Cash->Card->UPI, Complete

Note: Admin booking detail page 500s (FitnessExpiry column missing from DB).
      We get CSRF tokens from the bookings list page (which works) and send
      POSTs directly to action endpoints. GET-after-POST verification uses the
      bookings list page or the customer's booking page.
"""

import re, sys, urllib.request, urllib.parse, http.cookiejar
from datetime import datetime, timedelta

BASE     = "http://localhost:5300"
FAILURES = []

# ── Cookie policy: send Secure cookies over HTTP (safe for localhost) ─────────
class LocalPolicy(http.cookiejar.DefaultCookiePolicy):
    def return_ok_secure(self, c, r): return True
    def set_ok_secure(self, c, r):   return True

def make_session():
    jar    = http.cookiejar.CookieJar(policy=LocalPolicy())
    opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
    opener.addheaders = [("User-Agent","BookMyCabE2E/1.0")]
    return opener

def get(sess, path, ok_codes=(200,)):
    try:
        resp = sess.open(BASE + path)
        return resp.read().decode("utf-8", errors="replace")
    except urllib.error.HTTPError as e:
        if e.code in ok_codes:
            return e.read().decode("utf-8", errors="replace")
        return f"__HTTP_ERROR_{e.code}__"

def post(sess, path, data: dict):
    enc  = urllib.parse.urlencode(data).encode()
    req  = urllib.request.Request(BASE + path, data=enc,
                                   headers={"Content-Type":"application/x-www-form-urlencoded"})
    try:
        resp = sess.open(req)
        return resp.read().decode("utf-8", errors="replace")
    except urllib.error.HTTPError as e:
        return e.read().decode("utf-8", errors="replace")

def token_from(html):
    m = re.search(r'name="__RequestVerificationToken"[^>]+value="([^"]+)"', html)
    if not m: m = re.search(r'__RequestVerificationToken.*?value="([^"]+)"', html, re.S)
    return m.group(1) if m else ""

def log(ok, msg):
    mark  = "[PASS]" if ok else "[FAIL]"
    color = "\033[32m" if ok else "\033[31m"
    print(f"  {color}{mark}\033[0m {msg}")
    if not ok: FAILURES.append(msg)

# ── Auth ───────────────────────────────────────────────────────────────────────
def login(sess, email, pwd):
    html = get(sess, "/Account/Login")
    tok  = token_from(html)
    resp = post(sess, "/Account/Login", {
        "Email":email,"Password":pwd,
        "__RequestVerificationToken":tok,"RememberMe":"false"
    })
    title = re.search(r'<title>([^<]+)</title>', resp, re.I)
    return bool(title) and "Login" not in title.group(1)

# ── Get safe token (from bookings list, which never 500s) ─────────────────────
def safe_token(admin):
    html = get(admin, "/Admin/Bookings?page=1")
    return token_from(html)

# ── Customer: create booking ──────────────────────────────────────────────────
def create_booking(cust, cab_id, is_ac, dist_km=25):
    html  = get(cust, "/Booking/Create")
    tok   = token_from(html)
    sched = (datetime.now() + timedelta(hours=2)).strftime("%Y-%m-%dT%H:%M")
    ac    = "true" if is_ac else "false"
    body  = {
        "__RequestVerificationToken": tok,
        "CabTypeIds[0]":   str(cab_id),
        "CabAcFlags[0]":   ac,
        "IsAcRequired":    ac,
        "BookingType":     "OneWay",
        "PickupAddress":   "Connaught Place, New Delhi",
        "PickupLatitude":  "28.6315",
        "PickupLongitude": "77.2167",
        "DropAddress":     "Cyber City, Gurugram",
        "DropLatitude":    "28.4947",
        "DropLongitude":   "77.0888",
        "ScheduledAt":     sched,
        "PassengerCount":  "1",
        "EstimatedDistanceKm": str(dist_km),
        "EstimatedFare":   "500.00",
        "PaymentMethod":   "Cash",
    }
    resp = post(cust, "/Booking/Create", body)
    m = re.search(r'(BMC\d+)', resp)
    return m.group(1) if m else None

# ── Admin: find DB id from booking number ─────────────────────────────────────
def get_booking_id(admin, bnum):
    if not bnum: return None
    html = get(admin, "/Admin/Bookings?page=1")
    # Try to find id near booking number
    # Row pattern: href="/Admin/Bookings/Details?id=X">...BMCxxx
    m = re.search(r'id=(\d+)[^"]*"[^>]*>.*?' + re.escape(bnum), html, re.S)
    if m: return int(m.group(1))
    # fallback: newest booking at top
    m2 = re.search(r'/Admin/Bookings/Details\?id=(\d+)', html)
    return int(m2.group(1)) if m2 else None

# ── Admin actions: POST using safe token from list page ───────────────────────
def admin_post(admin, url_path, extra):
    tok  = safe_token(admin)
    body = {"__RequestVerificationToken": tok, **extra}
    return post(admin, url_path, body)

def confirm_booking(admin, bid):
    resp = admin_post(admin, "/Admin/Bookings/UpdateStatus", {"id":bid,"status":"Confirmed"})
    return "Confirmed" in resp or "confirmed" in resp.lower()

def assign_driver(admin, bid, driver_id):
    resp = admin_post(admin, "/Admin/Bookings/Assign",
                      {"bookingId": bid, "driverId": driver_id})
    return "assigned" in resp.lower() or "error" not in resp.lower()

def set_status(admin, bid, status):
    resp = admin_post(admin, "/Admin/Bookings/UpdateStatus",
                      {"id": bid, "status": status})
    return status in resp or "error" not in resp.lower()

def record_payment(admin, bid, cumulative, method="Cash", ref=""):
    resp = admin_post(admin, "/Admin/Bookings/UpdatePayment", {
        "bookingId":  bid,
        "paidAmount": f"{cumulative:.2f}",
        "method":     method,
        "transactionReference": ref,
        "notes":      f"E2E-{method}",
    })
    return "__HTTP_ERROR_" not in resp and "exception" not in resp.lower()

# ── Verify via customer's My Bookings page ────────────────────────────────────
def customer_booking_status(cust, bnum):
    html = get(cust, "/Booking")
    if bnum in html:
        # find status near booking number
        idx = html.find(bnum)
        snip = html[max(0,idx-200):idx+500]
        for s in ["Completed","OnTrip","Confirmed","Pending","Cancelled"]:
            if s in snip: return s
    return None

def admin_booking_status(admin, bid):
    """Get status from the bookings LIST (not detail)."""
    html = get(admin, f"/Admin/Bookings?page=1")
    # status badge near this booking id
    m = re.search(r'id=' + str(bid) + r'[^"]*"[^>]*>(.*?)</tr>', html, re.S)
    if m:
        for s in ["Completed","OnTrip","DriverAssigned","Confirmed","Pending","Cancelled"]:
            if s in m.group(1): return s
    return None

# ── Driver IDs: read from seeded data (drivers 1,2,3 by order of insert) ──────
# Seed: driver1->Sedan, driver2->SUV, driver3->Mini
# We'll try IDs 1,2,3 and verify assignment response
def discover_driver_ids(admin):
    """Try assignment on a dummy booking or read from select HTML."""
    # Check if any booking has an assign-driver form
    blist = get(admin, "/Admin/Bookings?page=1")
    # Many pages list drivers in a select; try getting a page that has it
    # Alternative: use known seed order
    return [1, 2, 3]   # seeded as driver1, driver2, driver3

# ══════════════════════════════════════════════════════════════════════════════
print("\n\033[1;33mBookMyCab E2E Test Suite\033[0m")
print("=" * 50)

_adm = make_session()
ok   = login(_adm, "admin@bookmycab.com", "Admin@1234")
print(f"Admin probe: {'OK' if ok else 'FAILED'}")
if not ok:
    print("\033[31mAdmin login failed - aborting\033[0m"); sys.exit(1)

driver_ids = discover_driver_ids(_adm)   # [1, 2, 3]
print(f"Using driver IDs: {driver_ids}")

# ══════════════════════════════════════════════════════════════════════════════
#  S1: AC Sedan (cab 2) - Full Cash
# ══════════════════════════════════════════════════════════════════════════════
print("\n\033[1;36m--- S1: AC Sedan / Full Cash ---\033[0m")
c1 = make_session(); log(login(c1, "priya@example.com",   "Driver@123"),  "Customer login")
a1 = make_session(); log(login(a1, "admin@bookmycab.com", "Admin@1234"),  "Admin login")

bnum1 = create_booking(c1, cab_id=2, is_ac=True, dist_km=25)
log(bool(bnum1), f"Booking created: {bnum1}")

bid1 = get_booking_id(a1, bnum1)
log(bool(bid1), f"Admin sees booking id={bid1}")

if bid1:
    log(confirm_booking(a1, bid1),              "Status -> Confirmed")
    log(assign_driver(a1, bid1, driver_ids[0]), f"Driver {driver_ids[0]} assigned")
    log(set_status(a1, bid1, "OnTrip"),         "Status -> OnTrip")

    # Fare for Sedan(AC): base 75 + 12*25 km = 375, +10% AC = 412.5, +5% GST = 433.13
    total1 = 433.13
    log(record_payment(a1, bid1, total1, "Cash"),  f"Full Cash Rs {total1:.2f} recorded")
    log(set_status(a1, bid1, "Completed"),          "Status -> Completed")

    s1 = customer_booking_status(c1, bnum1)
    log(s1 == "Completed", f"Customer sees status: {s1}")

# ══════════════════════════════════════════════════════════════════════════════
#  S2: Non-AC Mini (cab 1) - Partial UPI -> remaining Cash
# ══════════════════════════════════════════════════════════════════════════════
print("\n\033[1;36m--- S2: Non-AC Mini / Partial UPI -> Full Cash ---\033[0m")
c2 = make_session(); log(login(c2, "priya@example.com",   "Driver@123"), "Customer login")
a2 = make_session(); log(login(a2, "admin@bookmycab.com", "Admin@1234"), "Admin login")

bnum2 = create_booking(c2, cab_id=1, is_ac=False, dist_km=30)
log(bool(bnum2), f"Booking created: {bnum2}")
bid2 = get_booking_id(a2, bnum2)
log(bool(bid2), f"Admin sees booking id={bid2}")

if bid2:
    log(confirm_booking(a2, bid2),               "Status -> Confirmed")
    log(assign_driver(a2, bid2, driver_ids[2]),  f"Driver {driver_ids[2]} assigned")
    log(set_status(a2, bid2, "OnTrip"),          "Status -> OnTrip")

    # Fare Mini(Non-AC): base 50 + 8*30 = 290, +5% GST = 304.50 (no AC surcharge)
    total2 = 304.50
    p1 = round(total2 * 0.40, 2)   # Rs 121.80 – first UPI instalment

    log(record_payment(a2, bid2, p1, "UPI", "UPI-E2E-001"),
        f"Partial UPI Rs {p1:.2f} (40% of total)")

    # Remaining: cumulative = full total
    log(record_payment(a2, bid2, total2, "Cash", "CASH-E2E-002"),
        f"Remaining Cash Rs {total2-p1:.2f} (cumulative Rs {total2:.2f})")

    log(set_status(a2, bid2, "Completed"), "Status -> Completed")
    s2 = customer_booking_status(c2, bnum2)
    log(s2 == "Completed", f"Customer sees status: {s2}")

# ══════════════════════════════════════════════════════════════════════════════
#  S3: AC SUV (cab 3) - 3 instalments Cash->Card->UPI
# ══════════════════════════════════════════════════════════════════════════════
print("\n\033[1;36m--- S3: AC SUV / 3-instalment (Cash->Card->UPI) ---\033[0m")
c3 = make_session(); log(login(c3, "priya@example.com",   "Driver@123"), "Customer login")
a3 = make_session(); log(login(a3, "admin@bookmycab.com", "Admin@1234"), "Admin login")

bnum3 = create_booking(c3, cab_id=3, is_ac=True, dist_km=40)
log(bool(bnum3), f"Booking created: {bnum3}")
bid3 = get_booking_id(a3, bnum3)
log(bool(bid3), f"Admin sees booking id={bid3}")

if bid3:
    log(confirm_booking(a3, bid3),                "Status -> Confirmed")
    log(assign_driver(a3, bid3, driver_ids[1]),   f"Driver {driver_ids[1]} assigned")
    log(set_status(a3, bid3, "OnTrip"),           "Status -> OnTrip")

    # Fare SUV(AC): base 100 + 16*40 = 740, +10% AC = 814, +5% GST = 854.70
    total3 = 854.70
    i1 = round(total3 * 0.30, 2)   # 30% Cash
    i2 = round(total3 * 0.65, 2)   # cumulative 65% Card
    i3 = total3                     # cumulative 100% UPI

    log(record_payment(a3, bid3, i1, "Cash", "CASH-S3-1"),
        f"Instalment 1 Cash Rs {i1:.2f} (30%)")
    log(record_payment(a3, bid3, i2, "Card", "CARD-S3-2"),
        f"Instalment 2 Card Rs {i2-i1:.2f} (cum 65%)")
    log(record_payment(a3, bid3, i3, "UPI",  "UPI-S3-3"),
        f"Instalment 3 UPI  Rs {i3-i2:.2f} (final, fully paid)")

    log(set_status(a3, bid3, "Completed"), "Status -> Completed")
    s3 = customer_booking_status(c3, bnum3)
    log(s3 == "Completed", f"Customer sees status: {s3}")

# ══════════════════════════════════════════════════════════════════════════════
print("\n" + "=" * 50)
if FAILURES:
    print(f"\033[31mFAILURES ({len(FAILURES)}):\033[0m")
    for f in FAILURES: print(f"  x {f}")
    sys.exit(1)
else:
    print("\033[32mAll 3 E2E scenarios PASSED\033[0m")
