# Network monitor

![Tests](https://github.com/raniacodes/network-monitor/actions/workflows/tests.yml/badge.svg)

I built this to keep an eye on devices, websites and services on a network. It checks each one every 30 seconds, shows what's up or down, and sends a Discord message when something breaks or comes back.

![The dashboard with a list of devices and a response time chart](screenshots/dashboard.jpg)

*The devices and numbers in the screenshots are made up.*

## What it does

- Checks things three ways: ping, loading a website, or connecting to a port
- Keeps a history of outages with how long they lasted and why
- Charts response times over the last hour, day or week
- Sends Discord alerts, one when something goes down and one when it's back
- Has a login, so only you can see it or change anything

![The outage history](screenshots/outages.jpg)

## How it works

There are three parts:

- **checker** (Python) runs the checks and sends the results to the API
- **api** (C#, ASP.NET Core, SQL Server) saves the results and decides what counts as down
- **dashboard** (React, TypeScript) shows it all

One missed check doesn't mean much, so a device has to miss three in a row before it counts as down. If the checker stops, everything changes to Unknown after two minutes instead of staying green.

A week of checks is about 20,000 rows for each device. SQL Server averages them into small time slots so the chart only has to load about 85 points.

The dashboard uses a normal login. The checker has its own key, which only lets it read the device list and send results. Passwords and keys are saved as hashes.

## Running it with Docker

You need Docker. SQL Server's license has to be accepted before it will run, so read it first and set `ACCEPT_EULA=Y` if you agree.

```
docker compose up -d
docker compose run --rm api setup
```

The setup command asks you to pick a login. Then open http://localhost:8080. Add `DISCORD_WEBHOOK_URL` to turn on alerts.

## Running it without Docker

You need Windows, the .NET 10 SDK, SQL Server LocalDB, Node 22 and Python 3.12.

Set up the database, pick your login and start the API. The setup command also makes the checker's key. Run it again if you forget your password.

```
dotnet tool restore
dotnet ef database update --project api/NetworkMonitor.Api
dotnet run --project api/NetworkMonitor.Api -- setup
dotnet run --project api/NetworkMonitor.Api
```

Start the dashboard in a second terminal, then open http://localhost:5173:

```
cd dashboard
npm install
npm run dev
```

Start the checker in a third one:

```
cd checker
python -m venv .venv
.venv\Scripts\pip install -r requirements.txt
.venv\Scripts\python checker.py
```

### Discord alerts

These are off until you add a webhook link. Make one in your Discord channel's settings under Integrations, then run:

```
dotnet user-secrets set "Discord:WebhookUrl" "your link" --project api/NetworkMonitor.Api
```

## Tests

These run on GitHub every time I upload something. To run them yourself:

```
dotnet test
cd checker
.venv\Scripts\python -m unittest
```

## What's missing

It isn't set up for HTTPS yet, so it should only run on your own computer. There's only one login, not separate accounts. If Discord is down when an alert goes out, that alert isn't sent again.
