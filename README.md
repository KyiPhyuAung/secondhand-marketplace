<div align="center">

<img src="docs/media/nexora-banner.gif" alt="Nexora — tech worth passing on. Animated connected branches." width="100%"/>

# NEXORA

**Discover better tech. Connect with confidence. Give devices a second life.**

A social secondhand technology marketplace built with ASP.NET Core MVC.

![Release](https://img.shields.io/badge/Studio-R9.9.7-8B5CF6?style=for-the-badge)
![Platform](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Database](https://img.shields.io/badge/PostgreSQL-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)
![Realtime](https://img.shields.io/badge/SignalR-Realtime-14B8A6?style=for-the-badge)

[Explore features](#the-nexora-experience) · [Architecture](#architecture) · [Get started](#getting-started) · [Source](Marketplace.Web)

<sub>Studio R9.9.7 · Seller Studio · Fiona Edition heritage</sub>

</div>

---

## ✦ About Nexora

Nexora brings device discovery, seller tools and social connections into a single marketplace. Find a pre-owned laptop, phone or tablet, learn about its seller, start a conversation, negotiate an offer and manage your own listings.

The project is designed for desktop, tablet and mobile browsers, with a focus on a responsive, contact-first experience.

## The Nexora experience

<div align="center">
<img src="docs/media/nexora-flow.gif" width="100%" alt="Animated feature map: Browse, Connect, List, Insights"/>
</div>

| Experience | What you can do |
| :--- | :--- |
| 🔎 **Discover** | Browse devices, filter by specifications, brand and price, and explore seller listings. |
| 🏷️ **Seller Studio** | Create and edit listings, manage availability and update sold status. |
| 💬 **Nexora Connect** | Message sellers about a device or chat directly with other users; negotiate offers, share photos, and unsend messages. |
| ⚡ **Conversation tools** | Typing indicators, emoji, local reaction GIFs, conversation mute and delete controls. |
| 🔔 **Notifications** | In-app alerts, grouped interest notifications and optional web push on supported browsers. |
| 👥 **People** | Explore public profiles, discover other listings and make connections. |
| 📊 **Insights** | Track listing activity and seller performance. |
| 🛡️ **Safety & privacy** | Configure privacy preferences, block users and report concerns through Safety Center. |

<div align="center">

<img src="Marketplace.Web/wwwroot/art/nexora/reactions/hello.gif" width="54" alt="Hello"/>
<img src="Marketplace.Web/wwwroot/art/nexora/reactions/deal.gif" width="54" alt="Deal"/>
<img src="Marketplace.Web/wwwroot/art/nexora/reactions/love.gif" width="54" alt="Love"/>
<img src="Marketplace.Web/wwwroot/art/nexora/reactions/celebrate.gif" width="54" alt="Celebrate"/>
<img src="Marketplace.Web/wwwroot/art/nexora/reactions/sold.gif" width="54" alt="Sold"/>

<sub>Local Nexora reaction assets — no external GIF search API required.</sub>

</div>

## Architecture

```mermaid
flowchart TD
    A["Desktop · Tablet · Mobile browser"]
    B["ASP.NET Core MVC"]
    C["Identity & authorization"]
    D["Entity Framework Core"]
    E[("PostgreSQL")]
    F["SignalR · real-time events"]
    G["UI · static media"]
    A <-->|HTTP| B
    A <-->|Live updates| F
    B --> C
    B --> D
    D --> E
    B --> F
    B --> G
```

### Technology stack

| Layer | Technology |
| :--- | :--- |
| Application | ASP.NET Core MVC, C#, .NET 10 |
| UI | Razor views, CSS, JavaScript |
| Data access | Entity Framework Core |
| Database | PostgreSQL |
| Authentication | ASP.NET Core Identity |
| Real-time communication | SignalR |
| Tooling | .NET CLI, EF Core migrations, Git |

## Getting started

### 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL](https://www.postgresql.org/download/)
- [Git](https://git-scm.com/downloads)
- A local PostgreSQL database and a development database user

### 2. Clone the repository

```bash
git clone https://github.com/KyiPhyuAung/secondhand-marketplace.git
cd secondhand-marketplace
dotnet --version
```

### 3. Configure the database

Run from the repository root. Replace the example connection string with your development database credentials.

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Host=localhost;Port=5432;Database=nexora_dev;Username=YOUR_USER;Password=YOUR_PASSWORD' --project Marketplace.Web/Marketplace.Web.csproj
```

Use .NET User Secrets for local credentials. Never commit real database passwords, administrator credentials or web push private keys.

### 4. Build and apply migrations

Install the matching EF Core 10.x CLI if it is not already installed.

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet build Marketplace.Web/Marketplace.Web.csproj
dotnet ef database update --project Marketplace.Web/Marketplace.Web.csproj
```

On macOS or Linux, replace the PowerShell environment assignment above with `export ASPNETCORE_ENVIRONMENT=Development`.

> Back up an existing database before applying migrations. Run these steps against a development database.

### 5. Start Nexora

**Windows PowerShell**

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project Marketplace.Web/Marketplace.Web.csproj --no-launch-profile --urls http://localhost:5296
```

**macOS / Linux**

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project Marketplace.Web/Marketplace.Web.csproj --no-launch-profile --urls http://localhost:5296
```

Open **[http://localhost:5296](http://localhost:5296)** in your browser.

For multi-device development, use your host computer's current LAN IP, an appropriate listener configuration and a trusted network. Use disposable test accounts for HTTP LAN testing. Browser push requires a supported secure context and optional server-side configuration; it is not guaranteed over plain LAN HTTP.

## 📁 Repository guide

| Path | Purpose |
| :--- | :--- |
| [Marketplace.Web/Controllers](Marketplace.Web/Controllers) | MVC endpoints and marketplace workflows |
| [Marketplace.Web/Views](Marketplace.Web/Views) | Razor pages and shared UI |
| [Marketplace.Web/Migrations](Marketplace.Web/Migrations) | Database schema history |
| [Marketplace.Web/wwwroot](Marketplace.Web/wwwroot) | Styles, scripts and application artwork |
| [Marketplace.Web/Program.cs](Marketplace.Web/Program.cs) | Application configuration and service registration |
| [docs/media](docs/media) | Original animated README graphics |

## 🔐 Development and privacy

- Local database records and user uploads do not travel with the current source snapshot.
- Keep credentials in User Secrets or environment variables.
- Optional admin seeding uses `SeedAdmin:Email` and `SeedAdmin:Password`.
- Optional web push needs configured keys and browser permission.
- Use HTTPS, production-grade secret management and proper deployment configuration before exposing the app publicly.

## ◈ Studio release

**R9.9.7 — Seller Studio**

This repository contains the current Nexora Studio source snapshot. The project continues to evolve around marketplace discovery, seller workflows, social messaging and safety.

<div align="center">

<img src="Marketplace.Web/wwwroot/art/nexora/mark.svg" width="64" alt="Nexora mark"/>

**Built for the next owner.**

<sub>Nexora · Fiona-inspired · A second life for technology</sub>

[View source on GitHub](https://github.com/KyiPhyuAung/secondhand-marketplace)

</div>
