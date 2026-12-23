# Real-Time Chat

A one-to-one chat service in ASP.NET Core and Angular, built around three pieces of
infrastructure with distinct jobs: **SignalR** carries messages, **Redis** tracks presence
and fans out between hub instances, and **RabbitMQ** carries side effects that must survive
a restart.

The interesting part is not that messages appear. It is what happens when they don't:
reconnects, duplicate suppression, and the difference between at-most-once and at-least-once
delivery.

## Why three pieces of infrastructure

Redis pub/sub is at-most-once and ephemeral. A subscriber that is down misses the message
permanently. That is the correct behaviour for "deliver to a socket that is open right now",
which is what the SignalR backplane does.

RabbitMQ is at-least-once, with acknowledgements, retries and dead-lettering. That is the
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
  replayed afterwards** through the same de-duplicating log, so nothing is lost or shown twice.
- History pages use **keyset pagination** over `(SentAt, _id)`, not skip/take. Offsets shift as
  the collection grows; cursors don't.

## Authentication

Passwords are PBKDF2-HMAC-SHA512 at 210,000 iterations with a per-user salt. Hashes from the
previous unsalted SHA-256 scheme still verify once and are rewritten on next login, so no
existing user is locked out and the weak hashes drain out of the database.

Access tokens live 15 minutes; refresh tokens 7 days and rotate on use. The client shares a
single in-flight refresh so that concurrent 401s cannot rotate the token out from under each
other.

WebSocket handshakes cannot carry an `Authorization` header, so the hub accepts the token from
the `access_token` query parameter — restricted to `/hubs` paths, so tokens never appear in
query strings on the REST endpoints.

## Architecture

```
client (Angular)
  domain/    pure logic, no framework imports — message log, grouping, cursors
  data/      HTTP and SignalR adapters
  features/  components and per-feature state
  core/      session, interceptors, guards

UserRegistration (ASP.NET Core)
  Hubs/      SignalR hub
  Services/  users, messages, presence, unread, JWT
  Messaging/ RabbitMQ connection, publisher, consumers
  Controllers/
```

Dependencies point inward: `domain` knows nothing about Angular, HTTP or SignalR, so its logic
is testable without a framework.

## Running it

Requires .NET 11 SDK, Node 20+, and Docker.

```bash
docker compose up -d
```

Brings up MongoDB, Redis and RabbitMQ. RabbitMQ's management UI is at
http://localhost:15672 (chat / chat).

```bash
cd UserRegistration
dotnet user-secrets init
dotnet user-secrets set "UserReg:ConnectionString" "mongodb://chat:chat@localhost:27018/?authSource=admin"
dotnet user-secrets set "JWTKey" "<32+ bytes of random>"
dotnet run
```

```bash
cd client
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

## What this does not do

Stated plainly, because they are design decisions rather than oversights:

- **No transactional outbox.** If RabbitMQ is unreachable when a message is sent, the event is
  logged and dropped, and an unread count can drift. The fix is to write the event to MongoDB in
  the same operation as the message and relay from there. Chat availability was prioritised over
  side-effect durability.
- **One-to-one only.** Conversation ids are derived from the two usernames rather than stored, so
  there is no conversations collection to keep in sync — and no path to group chat without one.
- **Tokens in `localStorage`.** Readable by any XSS on the page. An httpOnly cookie would be safer
  but does not fit bearer tokens plus SignalR's query-string handshake.
- **Anyone can message anyone.** There is no contact request or block.
- **No test suite.** The pure logic in `domain/` and the idempotency path in `AppendAsync` are the
  first things that should get one.
