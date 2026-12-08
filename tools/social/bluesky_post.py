#!/usr/bin/env python3
"""Posts the day's Heart of Tellur short to Bluesky: video + text with clickable hashtags + a closing line with the itch
link (rotates daily). Adapted from The Pilgrim's Penance poster (same account, capuastudios.bsky.social).

Schedule: a JSON list of {"date": "YYYY-MM-DD", "video": "<file in --videos>", "text": "..."} (see
production/press/bluesky/calendario.json). State: <schedule>.posted.json records what went out, so a re-run never posts twice.
Credentials: an app password (Bluesky > Settings > Privacy and security > App passwords), read from the macOS Keychain.
The default service is Pilgrim's ("pilgrim-bluesky"), since it is the same account and the same app password:
    security add-generic-password -s pilgrim-bluesky -a <handle> -w        (prompts for the app password)
Usage:
    bluesky_post.py --schedule <json> --videos <dir> --handle <handle> [--keychain-service S] [--hour 20]
                    [--date YYYY-MM-DD] [--dry-run [--all]]
    --dry-run        prints what would be posted for --date (text, length, facets, video) and posts nothing
    --dry-run --all  checks every entry of the schedule (text <= 300 chars with its closer, video present, < 100 MB,
                     <= 3 min, one entry per date); exits 1 if any fails
Default --hour is 20 so Tellur never posts at the same time as Pilgrim (16:00). Standard library only.
"""
import argparse, datetime, json, os, re, subprocess, sys, time, urllib.error, urllib.parse, urllib.request

ENTRY = "https://bsky.social"
VIDEO = "https://video.bsky.app"
ITCH = "https://capuastudios.itch.io/heart-of-tellur"
SHOWN = "capuastudios.itch.io/heart-of-tellur"  # the link as shown in the post (the facet points at ITCH)
# Closing line appended to every post, picked by date so consecutive days differ (same spirit as Pilgrim's: human, short,
# asking for feedback). The full game is out on itch (4.99 USD) and the free demo (prologue + La Grieta) stays on the same
# page as the low-risk way in.
CLOSERS = [
    "Out now on itch. There's a free demo if you want to try it first: {link}",
    "If you play it, tell me what feels off. I read every reply: {link}",
    "The first zone is a free demo, so you can see if it's for you: {link}",
    "It's out on itch, and any feedback helps a lot: {link}",
    "Made it, shipped it, still fixing things. Tell me what you'd change: {link}",
    "Free demo or the full game, both on the same page: {link}",
    "Honest feedback is the best thing you can give me right now: {link}",
]


def closer(date):
    """The closing line for a post date (YYYY-MM-DD): rotates through CLOSERS, one step per day."""
    return CLOSERS[datetime.date.fromisoformat(date).toordinal() % len(CLOSERS)].format(link=SHOWN)


def full_text(e):
    """The post exactly as it goes out: the entry's text plus its closer (unless the text already carries the link)."""
    return e["text"] if SHOWN in e["text"] else e["text"] + "\n\n" + closer(e["date"])


def log(msg):
    print(datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S"), msg, flush=True)


def http(method, url, token=None, body=None, ctype="application/json", timeout=300):
    data = None
    headers = {}
    if token:
        headers["Authorization"] = "Bearer " + token
    if body is not None:
        data = body if isinstance(body, bytes) else json.dumps(body).encode()
        headers["Content-Type"] = ctype
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r:
            raw = r.read()
            return r.status, (json.loads(raw) if raw else {})
    except urllib.error.HTTPError as e:
        raw = e.read()
        try:
            return e.code, json.loads(raw)
        except Exception:
            return e.code, {"raw": raw.decode(errors="replace")}


def facets(text):
    """Clickable #tags and links (byte offsets, as the AT Protocol wants)."""
    out = []
    b = text.encode()
    for m in re.finditer(re.escape(SHOWN), text):
        if m.start() >= 8 and text[m.start() - 8:m.start()] == "https://":
            continue
        s, e = len(text[:m.start()].encode()), len(text[:m.end()].encode())
        out.append({"index": {"byteStart": s, "byteEnd": e}, "features": [{"$type": "app.bsky.richtext.facet#link", "uri": ITCH}]})
    for m in re.finditer(r"https?://\S+", text):
        s, e = len(text[:m.start()].encode()), len(text[:m.end()].encode())
        out.append({"index": {"byteStart": s, "byteEnd": e}, "features": [{"$type": "app.bsky.richtext.facet#link", "uri": m.group(0)}]})
    for m in re.finditer(r"(?<![\w/])#([A-Za-z][\w]*)", text):
        s, e = len(text[:m.start()].encode()), len(text[:m.end()].encode())
        out.append({"index": {"byteStart": s, "byteEnd": e}, "features": [{"$type": "app.bsky.richtext.facet#tag", "tag": m.group(1)}]})
    assert all(f["index"]["byteEnd"] <= len(b) for f in out)
    return out


def keychain_password(service, handle):
    r = subprocess.run(["security", "find-generic-password", "-s", service, "-a", handle, "-w"], capture_output=True, text=True)
    if r.returncode != 0:
        sys.exit("no app password in the Keychain (service %s, account %s)" % (service, handle))
    return r.stdout.strip()


def video_size(path):
    try:
        r = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height", "-of", "csv=p=0", path],
                           capture_output=True, text=True)
        w, h = r.stdout.strip().split(",")[:2]
        return int(w), int(h)
    except Exception:
        return 1080, 1920


def video_duration(path):
    try:
        r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                           capture_output=True, text=True)
        return float(r.stdout.strip())
    except Exception:
        return -1.0


def check_all(sched, videos):
    """--dry-run --all: every entry as it would go out. Prints one line per entry and the problems; returns their count."""
    bad = 0
    dates = [e["date"] for e in sched]
    for d in sorted(set(x for x in dates if dates.count(x) > 1)):
        print("PROBLEM: more than one entry on %s" % d); bad += 1
    for e in sorted(sched, key=lambda e: e["date"]):
        text = full_text(e)
        path = os.path.join(videos, e["video"])
        probs = []
        if len(text) > 300:
            probs.append("text over 300 characters")
        if not os.path.exists(path):
            probs.append("missing video")
            w = h = 0; mb = dur = 0.0
        else:
            w, h = video_size(path); mb = os.path.getsize(path) / 1e6; dur = video_duration(path)
            if mb >= 100: probs.append("video over 100 MB")
            if dur > 180 or dur <= 0: probs.append("video duration %.1f s" % dur)
        tags = [f["features"][0]["tag"] for f in facets(text) if "tag" in f["features"][0]]
        links = [f["features"][0]["uri"] for f in facets(text) if "uri" in f["features"][0]]
        print("%s %s%s | %d chars | %dx%d %.1f s %.1f MB | tags %s | link %s%s" % (
            e["date"], e["video"], "", len(text), w, h, dur, mb, " ".join(tags),
            " ".join(links), "".join(" | PROBLEM: " + p for p in probs)))
        print("    " + text.replace("\n", "\n    "))
        bad += len(probs)
    print("%d entries, %d problems" % (len(sched), bad))
    return bad


def upload_video(session, path):
    did, token = session["did"], session["accessJwt"]
    pds = next(s["serviceEndpoint"] for s in session["didDoc"]["service"] if s["id"].endswith("atproto_pds"))
    host = urllib.parse.urlparse(pds).hostname
    exp = int(time.time()) + 1800
    q = urllib.parse.urlencode({"aud": "did:web:" + host, "lxm": "com.atproto.repo.uploadBlob", "exp": exp})
    st, auth = http("GET", pds + "/xrpc/com.atproto.server.getServiceAuth?" + q, token)
    if st != 200:
        raise RuntimeError("getServiceAuth %s %s" % (st, auth))
    name = os.path.basename(path)
    with open(path, "rb") as f:
        data = f.read()
    q = urllib.parse.urlencode({"did": did, "name": name})
    st, job = http("POST", VIDEO + "/xrpc/app.bsky.video.uploadVideo?" + q, auth["token"], data, "video/mp4", timeout=900)
    if st not in (200, 409) or "jobId" not in job:
        raise RuntimeError("uploadVideo %s %s" % (st, job))
    job_id = job["jobId"]
    log("video uploaded, job %s; waiting for processing" % job_id)
    for _ in range(180):
        st, js = http("GET", VIDEO + "/xrpc/app.bsky.video.getJobStatus?" + urllib.parse.urlencode({"jobId": job_id}))
        status = js.get("jobStatus", {})
        if status.get("blob"):
            return status["blob"]
        if status.get("state") == "JOB_STATE_FAILED":
            raise RuntimeError("video processing failed: %s" % status)
        time.sleep(5)
    raise RuntimeError("video processing timed out")


def create_post(session, record):
    st, res = http("POST", ENTRY + "/xrpc/com.atproto.repo.createRecord", session["accessJwt"],
                   {"repo": session["did"], "collection": "app.bsky.feed.post", "record": record})
    if st != 200:
        raise RuntimeError("createRecord %s %s" % (st, res))
    return res


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--schedule", required=True)
    ap.add_argument("--videos", required=True)
    ap.add_argument("--handle", required=True)
    ap.add_argument("--keychain-service", default="pilgrim-bluesky",
                    help="Keychain service holding the app password (default: Pilgrim's, same account)")
    ap.add_argument("--date", default=datetime.date.today().isoformat())
    ap.add_argument("--hour", type=int, default=20, help="post from this local hour on (Pilgrim posts from 16)")
    ap.add_argument("--dry-run", action="store_true", help="post nothing; show what would go out for --date")
    ap.add_argument("--all", action="store_true", help="with --dry-run: check every entry of the schedule")
    a = ap.parse_args()

    with open(a.schedule) as f:
        sched = json.load(f)
    if a.all:
        if not a.dry_run:
            sys.exit("--all only goes with --dry-run")
        sys.exit(1 if check_all(sched, a.videos) else 0)
    state_path = os.path.splitext(a.schedule)[0] + ".posted.json"
    posted = json.load(open(state_path)) if os.path.exists(state_path) else {}

    # Catch-up (the Mac may have been off at the hour): post the earliest entry due by today that has not gone out,
    # at most one per day, and only from --hour on. Runs hourly + at login, so a missed day posts at the next chance.
    if a.date == datetime.date.today().isoformat() and datetime.datetime.now().hour < a.hour and not a.dry_run:
        return
    if any(v.get("day") == a.date for v in posted.values() if isinstance(v, dict)) and not a.dry_run:
        return
    done = {k.split(" ", 1)[1] for k in posted}
    due = sorted((e for e in sched if e["date"] <= a.date and e["video"] not in done), key=lambda e: e["date"])
    todo = due[:1] if not a.dry_run else [e for e in sched if e["date"] == a.date]
    if not todo:
        log("nothing due for %s" % a.date); return
    for e in todo:
        key = e["date"] + " " + e["video"]
        if key in posted:
            log("already posted: %s" % key); continue
        path = os.path.join(a.videos, e["video"])
        if not os.path.exists(path):
            sys.exit("missing video " + path)
        text = full_text(e)
        n = len(text)
        if n > 300:
            sys.exit("text over 300 characters (%d): %s" % (n, e["video"]))
        w, h = video_size(path)
        if a.dry_run:
            log("DRY RUN %s: %s (%d chars, %dx%d, %.1f MB, %d facets)" % (key, text.replace("\n", " / "), n, w, h,
                os.path.getsize(path) / 1e6, len(facets(text))))
            continue
        st, session = http("POST", ENTRY + "/xrpc/com.atproto.server.createSession", None,
                           {"identifier": a.handle, "password": keychain_password(a.keychain_service, a.handle)})
        if st != 200:
            sys.exit("login failed %s %s" % (st, session))
        blob = upload_video(session, path)
        now = datetime.datetime.now(datetime.timezone.utc).isoformat().replace("+00:00", "Z")
        post = create_post(session, {"$type": "app.bsky.feed.post", "text": text, "facets": facets(text), "createdAt": now, "langs": ["en"],
                                     "embed": {"$type": "app.bsky.embed.video", "video": blob, "aspectRatio": {"width": w, "height": h}}})
        log("posted %s -> %s" % (key, post["uri"]))
        posted[key] = {"uri": post["uri"], "day": a.date}
        with open(state_path, "w") as f:
            json.dump(posted, f, indent=1)


if __name__ == "__main__":
    main()
