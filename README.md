# Network monitor

I built this to keep an eye on devices, websites and services on a network. It checks each one every 30 seconds, shows what's up or down, and sends a Discord message when something breaks or comes back.

![The dashboard with a list of devices and a response time chart](screenshots/dashboard.jpg)

*The devices and numbers in the screenshots are made up.*

## What it does

- Checks things three ways: ping, loading a website, or connecting to a port
- Keeps a history of outages with how long they lasted and why
- Charts response times over the last hour, day or week
- Sends Discord alerts, one when something goes down and one when it's back

![The outage history](screenshots/outages.jpg)

## How it works

There are three parts:

- **checker** (Python) runs the checks and sends the results to the API
- **api** (C#, ASP.NET Core, SQL Server) saves the results and decides what counts as down
- **dashboard** (React, TypeScript) shows it all

One missed check doesn't mean much, so a device has to miss three in a row before it counts as down. If the checker stops, everything changes to Unknown after two minutes instead of staying green.

A week of checks is about 20,000 rows for each device. SQL Server averages them into small time slots so the chart only has to load about 85 points.

## Running it

You need Windows, the .NET 10 SDK, SQL Server LocalDB, Node 22 and Python 3.12.

Set up the database and start the API:

```
dotnet tool restore
dotnet ef database update --project api/NetworkMonitor.Api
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

```
dotnet test
cd checker
.venv\Scripts\python -m unittest
```

## What's missing

There's no login yet, so it should only run on your own computer. If Discord is down when an alert goes out, that alert isn't sent again.
