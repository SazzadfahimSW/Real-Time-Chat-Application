# Real-Time Chat

A chat service in ASP.NET Core and Angular direct messages, group threads, invite links and
file attachments built around three pieces of infrastructure with distinct jobs: **SignalR**
carries messages, **Redis** tracks presence and fans out between hub instances, and **RabbitMQ**
carries side effects that must survive a restart.

The interesting part is not that messages appear. It is what happens when they don't:
reconnects, duplicate suppression, and the difference between at most once and at least once
delivery.

Live: https://realtime-chat-619t.onrender.com

> Hosted on Render's free tier, so the first request after an idle period wakes the container
> and can take the better part of a minute.

## Why three pieces of infrastructure

Redis pub/sub is atmost once and ephemeral. A subscriber that is down misses the message
permanently. That is the correct behaviour for "deliver to a socket that is open right now",
which is what the SignalR backplane does.

RabbitMQ is atleast once, with acknowledgements, retries and dead-lettering. That is the
correct behaviour for "this work must happen eventually" — unread counters, and later push
notifications or search indexing.

Different guarantees, different jobs. Using one tool for both means one of the two is wrong.

RabbitMQ deliberately sits **outside** the delivery path. A message goes client → hub →
MongoDB → recipient. The broker hop happens afterwards, so broker latency never delays a
message and a broker outage does not stop people chatting.

## Delivery guarantees

- Every message carries a **client-generated id**, created before the send. A unique index on
  `(ConversationId, ClientMessageId)` turns a retried send into a lookup rather than a second
  row, so a timeout followed by a retry cannot duplicate.
- Messages are **persisted before broadcast**. The failure mode is "stored but not delivered
  live", which reconnect repairs — not "delivered but never stored", which nothing repairs.
- On connect and on every reconnect the client walks `GET /api/Messages/since?cursor=…`
  forward from its stored position. Live messages arriving during that walk are **buffered and
  replayed afterwards** through the same de duplicating log, so nothing is lost or shown twice.
- History pages use **keyset pagination** over `(SentAt, _id)`, not skip/take. Offsets shift as
  the collection grows; cursors don't. Cursors are opaque and versioned (`v1|ticks|objectid`,
  base64url) so the shape can change without breaking clients mid page.

## Conversations, groups and invites

Conversations are stored documents, not ids derived from the participants. A direct
conversation carries a `DirectKey` the two usernames, ordered and joined — under a **partial
unique index**, so two people opening each other at the same moment converge on one
conversation instead of two. The index is partial (`$type: "string"`) because group
conversations have no `DirectKey`, and a plain unique index would collide on null.

Group membership changes are single atomic updates (`$addToSet` / `$pull`) rather than
read-modify-write, so two admins adding members concurrently cannot lose one of the additions.

An invite link is a random token on the conversation under its own partial unique index.
Creating one is idempotent: `FindOneAndUpdate` filtered on the token being absent returns the
existing token if a link was already generated, so pressing the button twice yields one link
rather than silently orphaning the first. Revoking unsets it, and old links stop resolving.

Authorisation on every conversation route goes through one membership lookup that returns null
for both "does not exist" and "you are not a member", and the hub raises the same
`Conversation not found` either way so the API cannot be used to probe which conversations
exist.

## Attachments

Uploads do not pass through the API. The client asks for a short lived **pre-signed PUT**, uploads
straight to object storage, then sends the message referencing the stored key. Downloads are
pre signed GETs, so the bucket itself stays private.

The server does not trust what the client says it uploaded. On send it re-reads the object's real
size and content type from storage, and rejects and deletes anything over the limit or outside the
allowed types. Keys are `{conversationId}/{guid}{ext}`, so download authorisation is a membership
check on the key's own prefix without a database round trip.

MinIO locally, any S3-compatible bucket in production.

## Authentication

Passwords are PBKDF2-HMAC-SHA512 at 210,000 iterations with a per user salt. Hashes from the
previous unsalted SHA-256 scheme still verify once and are rewritten on next login, so no
existing user is locked out and the weak hashes drain out of the database.

Usernames and emails are unique under a **case insensitive collation**, so `Sazzad` and `sazzad`
cannot both register.

Access tokens live 15 minutes; refresh tokens 7 days and rotate on use. The client shares a
single in flight refresh so that concurrent 401s cannot rotate the token out from under each
other.

WebSocket handshakes cannot carry an `Authorization` header, so the hub accepts the token from
the `access_token` query parameter — restricted to `/hubs` paths, so tokens never appear in
query strings on the REST endpoints.

## Architecture

```
client (Angular 20)
  domain/    pure logic, no framework imports — message log, grouping, avatars
  data/      HTTP and SignalR adapters
  features/  chat, auth, invite landing components and per feature state
  shared/    reusable form controls and validators
  core/      session, interceptors, guards, toasts

UserRegistration (ASP.NET Core)
  Hubs/      SignalR hub
  Services/  users, conversations, messages, presence, unread, storage, JWT, cursors
  Messaging/ RabbitMQ connection, publisher, consumers
  Controllers/
```

Dependencies point inward: `domain` knows nothing about Angular, HTTP or SignalR, so its logic
is testable without a framework.

## Running it

Requires .NET 11 SDK, Node 20+, and Docker.

```bash
cd UserRegistration
docker compose up -d
```

Brings up MongoDB, Redis, RabbitMQ and MinIO. RabbitMQ's management UI is at
http://localhost:15672 (chat / chat); MinIO's console is at http://localhost:9001.

```bash
dotnet user-secrets init
dotnet user-secrets set "UserReg:ConnectionString" "mongodb://chat:chat@localhost:27018/?authSource=admin"
dotnet user-secrets set "JWTKey" "<32+ bytes of random>"
dotnet run
```

```bash
cd ../client
npm install
ng serve
```

Open http://localhost:4200.

### Ports

Mongo is published on **27018** and RabbitMQ on **5772** rather than their defaults. On Windows,
Hyper-V reserves ranges that include 5672, and a bind refusal there looks identical to a port
conflict. Check with:

```
netsh interface ipv4 show excludedportrange protocol=tcp
```

On Linux the defaults are fine.

## Tests

```bash
dotnet test UserRegistration.Tests/UserRegistration.Tests.csproj
cd client && npm test
```

The backend suite covers cursor encoding and the password hashing rules as pure units, and runs
the message store against a real MongoDB through Testcontainers including the duplicate key
path, where a retried send has to return the first message rather than store a second. Docker
must be running for that part.

The client suite covers the `domain/` logic: the de duplicating, self sorting message log, the
day and sender grouping, avatar derivation, the age and password strength validators, and the
sign in return url handling.

Both run in CI on every push, and a deploy only fires if they pass.

## Deployment

A push to `master` runs the build and both test suites in GitHub Actions; only if that job
succeeds does a second job call Render's deploy hook. Render's own auto deploy is turned off, so
a red build cannot ship — the gate is the workflow, not Render.

Backing services in production are MongoDB Atlas, Redis Cloud, CloudAMQP and an S3 compatible
bucket. Every secret is a Render environment variable (`sync: false` in `render.yaml`); the
committed `appsettings.json` carries empty strings, never values.

## What this does not do

Stated plainly, because they are design decisions rather than oversights:

- **No transactional outbox.** If RabbitMQ is unreachable when a message is sent, the event is
  logged and dropped, and an unread count can drift. The fix is to write the event to MongoDB in
  the same operation as the message and relay from there. Chat availability was prioritised over
  side effect durability.
- **Tokens in `localStorage`.** Readable by any XSS on the page. An httpOnly cookie would be safer
  but does not fit bearer tokens plus SignalR's query string handshake.
- **Anyone can message anyone.** There is no contact request or block, by choice — the directory
  plus conversations model was preferred over friend requests.
- **No per group roles.** Any member can add or remove any other member. There is no owner or
  admin tier beyond `CreatedBy` being recorded.
- **No message editing, deletion or read receipts.** Unread counts are per conversation, not
  per message.
- **Thin coverage above the unit level.** There are no tests over the hub, the controllers or
  the RabbitMQ consumer; those paths are only exercised by hand.
