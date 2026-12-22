# EnergyTrading

[![CI](https://github.com/Janeksr/EnergyTrading/actions/workflows/ci.yml/badge.svg)](https://github.com/Janeksr/EnergyTrading/actions/workflows/ci.yml)

A small energy auction system in .NET. Producers and buyers submit bids for electricity delivered in a given hour, and a clearing service calculates one market price for everyone.

A learning project focused on asynchronous messaging, data access with EF Core and automated testing.

## How it works

1. The operator opens an auction for one delivery hour.
2. Sellers and buyers submit sealed bids: volume (MWh) and limit price (PLN/MWh).
3. Closing the auction starts clearing. Sell bids are sorted from cheapest, buy bids from most expensive, and matched while the buy price is at least the sell price.
4. Everyone accepted trades at the price of the last accepted sell bid. The result shows accepted bids, but never their limit prices.

## Architecture

```mermaid
flowchart LR
    client([Client]) -- REST --> bids[Bids service]
    bids --- db[(SQL Server)]
    bids -- AuctionClosed --> mq{{RabbitMQ}}
    mq -- AuctionClosed --> clearing[Clearing service]
    clearing -- AuctionCleared --> mq
    mq -- AuctionCleared --> bids
```

- **Bids service** (ASP.NET Core): the REST API, and the only service with a database.
- **Clearing service** (.NET worker): stateless; everything it needs arrives in the message.
- **Transactional outbox:** the `Closed` status and the `AuctionClosed` message are saved in one transaction, so neither exists without the other.
- **Concurrency:** a row lock keeps a bid from slipping into an auction that is being closed.

The services are split on purpose, to practise messaging; at this scale a monolith would do.

| Endpoint | What it does |
| --- | --- |
| `POST /auctions` | creates an auction |
| `POST /auctions/{id}/bids` | submits a bid |
| `POST /auctions/{id}/close` | closes the auction and starts clearing |
| `GET /auctions/{id}/result` | returns the status and, once cleared, the result |

## Tech stack

C#, .NET 10, ASP.NET Core, EF Core, SQL Server, RabbitMQ, MassTransit, xUnit, Testcontainers, Docker Compose, GitHub Actions.

## Running locally

You need the .NET 10 SDK and Docker.

1. Copy `.env.example` to `.env`, set both passwords and start SQL Server and RabbitMQ:

   ```bash
   docker compose up -d --wait
   ```

2. Give the services the same passwords:

   ```bash
   dotnet user-secrets set "Database:Password" '<MSSQL_SA_PASSWORD>' --project src/EnergyTrading.Bids
   dotnet user-secrets set "RabbitMq:Password" '<RABBITMQ_PASSWORD>' --project src/EnergyTrading.Bids
   dotnet user-secrets set "RabbitMq:Password" '<RABBITMQ_PASSWORD>' --project src/EnergyTrading.Clearing
   ```

3. Create the database:

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/EnergyTrading.Bids
   ```

4. Start each service in its own terminal:

   ```bash
   dotnet run --project src/EnergyTrading.Clearing
   dotnet run --project src/EnergyTrading.Bids
   ```

The API listens on `http://localhost:5143`, with its OpenAPI document at `/openapi/v1.json`. Request bodies:

```jsonc
// POST /auctions: a full hour in the future, in UTC
{ "deliveryStart": "2030-01-01T18:00:00Z" }

// POST /auctions/{id}/bids: bidSide is 0 for buy, 1 for sell
{ "bidSide": 1, "participant": "Seller1", "volume": 20, "price": 49.99 }
```

## Tests

```bash
dotnet test
```

Unit tests cover the domain rules and the clearing algorithm. Integration tests run the API against a real SQL Server in Testcontainers, so Docker must be running.

## Not done yet

- idempotent message handling and tests of retries and error queues,
- Docker images for the services, so that `docker compose up` starts everything.

## License

[MIT](LICENSE)

---

Built with AI assistance (Claude); architecture decisions and code review by me.
