# Cargo Sort server (Rush Week leaderboard and game analytics)

A small server that puts players into Rush Week groups of 30 and keeps their points. Empty seats in a
group are filled with computer rivals (marked `bot`), so a group always has 30 rows. The game works
without it: when the server can't be reached, the game shows its own computer rivals.

Plain Node.js 22.13 or newer, using Node's built-in SQLite. There are no packages to install.

## Run it on your computer

```
cd server
npm start          # http://localhost:8080/health -> {"ok":true}
npm test           # 10 tests
```

## Run it with Docker (for a cloud host)

```
docker build -t cargo-sort-server server
docker run -d --name cargo -p 8080:8080 -v cargo-data:/data -e ADMIN_KEY=choose-a-long-password --restart unless-stopped cargo-sort-server
```

The database is one file, `/data/cargo.db`, on the `cargo-data` volume. Back that file up.

If the host mounts a disk at `/data` owned by root, the container fixes the folder's owner when it starts (so "unable to open database file" should not happen). If it still does, make sure a writable disk or volume is mounted at `/data`.

Most Iranian cloud hosts (for example Liara or ArvanCloud) can run this Dockerfile directly. Put the
server behind HTTPS (the host usually gives you a domain with a certificate), set `TRUST_PROXY=1`
when it runs behind their proxy, and keep one instance (SQLite is a single file).

## Deploy from GitHub (automatic)

`.github/workflows/deploy-server.yml` runs the tests, builds the image, copies it to your server over SSH
and replaces the container (`server/deploy.sh`). It runs when files in `server/` change on `main`, or by hand
(Actions > Deploy server > Run workflow). If the new version doesn't answer `/health`, the previous one is put back.

1. On the server, make an SSH key for deploys and allow it: `ssh-keygen -t ed25519 -f deploy -N ""`, then add
   `deploy.pub` to `~/.ssh/authorized_keys` of the user that runs docker.
2. In GitHub, Settings > Secrets and variables > Actions, add `SERVER_HOST` (e.g. `nexo.ir`), `SERVER_USER`,
   `SERVER_SSH_KEY` (the text of the private key `deploy`), optional `SERVER_SSH_PORT` and `ADMIN_KEY`.
3. Check the settings at the top of the workflow: container name `cargo`, port `8070`, data volume `cargo-data`.
   They must match the container you run now (`docker inspect <name>` shows its volume), or the server starts
   with an empty database.

## Connect the game

- Unity: set `RushOnline.ServerUrl` in `Assets/Scripts/Game/RushOnline.cs` to your address, e.g.
  `https://cargo.example.ir`, and build.
- Web preview: open it with `?server=https://cargo.example.ir` at the end of the address.

## Settings

| Variable | Default | Meaning |
|---|---|---|
| `PORT` | 8080 | Port |
| `DB_PATH` | `./data/cargo.db` | Database file |
| `UTC_OFFSET` | 210 | Minutes from UTC; weeks start Saturday 00:00 at this offset (210 = Iran) |
| `BLOCKED_WORDS` | `./blocked-words.txt` | Words not allowed in player names, one per line |
| `ADMIN_KEY` | (none) | Password for the analytics dashboard at `/admin`. Without it the dashboard is off (events are still stored) |
| `EVENTS_KEEP_DAYS` | 120 | Single events older than this are deleted; daily player counts are kept |
| `TRUST_PROXY` | off | `1` behind a reverse proxy, to read the player's address from `X-Forwarded-For` |

## Analytics dashboard

The game sends its analytics events (the same ones GameAnalytics gets) to `POST /v1/events`, in batches.
Open `http://your-server/admin`, type the `ADMIN_KEY`, and you see:

- players ever, players today and in the last 7 days
- installs and players per day
- **do new players come back?** For each install day, how many played again 1, 3 and 7 days later
- **levels**: players, win rate, and how many players *stopped* at each level (their highest level, no play for 3 days).
  The red rows are where players give up.
- purchases (paid and failed), ads watched, boosters, offers shown, rate-prompt answers, stores and versions

Development builds are marked as test builds and left out unless you tick "include test builds".

Over plain `http://` the key travels unencrypted. Use a long random key, and move the server to HTTPS when you can.

## API

All answers are JSON. Every call except `/v1/join` needs the token that `/v1/join` returned.

| Call | Body or query | Answer |
|---|---|---|
| `POST /v1/join` | `{name, lang}` | `{token, name}` (a bad or empty name gets "Driver 1234") |
| `POST /v1/name` | `{token, name}` | `{name}`, or 400 `bad_name` |
| `POST /v1/score` | `{token, week, points, lang}` | the group (below); 409 if `week` is not this week |
| `GET /v1/group` | `?token=&lang=` | `{week, endsInSec, rank, points, rows: [{name, points, me, bot}]}` |
| `GET /v1/result` | `?token=&week=` | `{week, rank, points}` for a finished week (rank 0 = didn't play) |
| `POST /v1/events` | `{device, store, version, lang, dev, events: [{t, n, l, d}]}` (no token; up to 200 events) | `{ok, accepted}` |
| `GET /admin/data` | `?days=30&dev=0`, header `X-Admin-Key` | the dashboard numbers |

## Cheating limits

Points come from the phone, so the server only accepts them at a believable speed: at most 200 at once,
refilled at 20 per minute (a win gives about 10–40 points). Points never go down. Each address can
create at most 30 players an hour. Prizes are paid by the game from the rank the server reports.

## Privacy

The server stores a random token, the player's name and their weekly points. For analytics it stores a
random id the game makes on first start (not a phone id), the store, game version and language, and the
game events (levels played, ads watched, purchases). It stores no account or contact details. Mention the
name, points and gameplay statistics in the game's privacy policy.
