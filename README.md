# AFHP News Site  
_A school project for the **Lexicon .NET Training Program (2025)**_

![Homepage Screenshot](docs/homepage.png)  
![Admin Screenshot](docs/admin.png)

_Last updated: 2025-12-12_

**This repository is a sanitized personal copy maintained for portfolio purposes.** <br/>
(See https://github.com/philip0000000/AspNetCore-NewsPlatform-Functions/tree/main for the project this project is assosiated with)

---

## Overview
AFHP News Site is a web application built with **ASP.NET Core 8 MVC**, **Entity Framework Core**, and multiple **Azure services**.  
The goal is to create a complete news platform with user accounts, subscriptions, article management, external API data, and automated background tasks.  
This project is the second group assignment in the Lexicon .NET training program. It follows the course requirements, including Azure deployment, Blob Storage, Functions, and role-based access control.

---

## Main Features
- Front page with Latest News, Editor's Choice, and Most Popular sections  
- Article management (Writer, Editor, Admin roles)  
- Image upload with Azure Blob Storage integration  
- User registration, login, and email confirmation (Identity)  
- “My Page” for profile and subscription details  
- Subscription flow with card field validation and confirmation email  
- Weather API and external APIs for business news, electricity prices, currency rates, and payments
- Historical data stored for visualizations  
- Admin pages for managing users, roles, and subscriptions  
- Search function for articles  
- Azure Functions for:  
  - Newsletter sending  
  - Archiving old articles  
  - Image resizing on upload  
  - Saving API history  

---

## Technology Stack
- **ASP.NET Core 8 MVC**  
- **Entity Framework Core** (SQL Database)  
- **Azure App Service**  
- **Azure Blob Storage**  
- **Azure Table Storage**  
- **Azure Functions**  
- **GitHub Actions CI/CD**  
- **Bootstrap 5**

---

## Project Structure
Key folders in the solution:

- **Controllers** – Request handling for all site areas  
- **Services** – Business logic and API integrations  
- **Models / ViewModels** – DB entities and data for views  
- **Areas/Identity** – Registration, login, and account management  
- **Repository** – Subscription repository pattern  
- **Views** – Razor pages for all site features  
- **wwwroot** – CSS, JS, images, and static assets  

---

## Azure Functions Project
This solution also includes a second project: AFHP_NewsSite_Functions.
It handles all background automation required by the course:

 - **Image Resize (Blob Trigger)** - creates thumbnails when images are uploaded
 - **Newsletter Sender (Timer Trigger)** - sends scheduled personalized newsletters
 - **Article Archiving** - flags old articles as archived automatically
 - **API History Storage** - saves external API data (weather, currency, electricity, etc.) to Table Storage

These functions run independently from the main site and are deployed separately to Azure Function Apps.
When running locally, each function app uses its own configuration provided by Visual Studio or Azure Functions Core Tools.

---

## Setup Instructions

### 1. Clone repository
```bash
git clone <repo-url>
```

### 2. Update configuration files
Create or edit:

`appsettings.Development.json`

Add:
- SQL connection string  
- API keys (Business News API, Stripe)
- SMTP settings  
- Azure Blob + Table Storage settings  

### 3. Run database migrations
```bash
dotnet ef database update
```

### 4. Seed initial data
The project includes seeders for:
- Roles  
- Users  
- Categories  
- Articles  
- Subscriptions  

### 5. Run the project
```bash
dotnet run
```

### 6. Azure Deployment
The site is prepared for Azure App Service deployment using GitHub Actions.  
A workflow builds and deploys automatically when changes are pushed to the main branch.

---

## Test Accounts

The development seed creates the following users.  
All accounts use the password: **123**

### Admin
| Role  | Email               | Password |
|-------|----------------------|----------|
| Admin | admin@example.com    | 123      |

### Editor
| Role   | Email                | Password |
|--------|-----------------------|----------|
| Editor | editor@example.com    | 123      |

### Writers
| Role   | Email                | Password |
|--------|-----------------------|----------|
| Writer | writer@example.com    | 123      |
| Writer | writer2@example.com   | 123      |
| Writer | writer3@example.com   | 123      |

### Readers
| Role   | Email                | Password |
|--------|-----------------------|----------|
| Reader | alice@example.com    | 123      |
| Reader | bob@example.com      | 123      |
| Reader | cara@example.com     | 123      |

### Development-Only Seed Data (Optional)

In `Development` mode (local DB only), the system can optionally generate extra test data:  
additional Reader accounts and random Articles (via `SeedStressReadersAsync` and `SeedStressArticlesAsync`).  
The generated amounts can be adjusted in `Program.cs`.

---

## Agile Workflow
The team worked in sprints (approx. 2 weeks each) following the course's Agile guidelines.

Typical sprint steps:
- Sprint planning (choose 2–4 tasks)  
- Development  
- Demo / review  
- Retrospective  

This helped divide work into clear goals across the 8–9 week project period.

---

## Completed vs Planned Features

### ✔ Completed
- User registration, login, email confirmation  
- Role-based access (Reader, Writer, Editor, Admin)  
- Article CRUD + image upload to Blob Storage  
- Weather API integration  
- Extra API integration (Currency / Business / Electricity Price)  
- Subscription purchase flow  
- Admin dashboards for roles, users, and subscriptions  
- Search for articles  
- GitHub Actions build workflow  
- Azure deployment  
- Multiple View Components for homepage sections  
- Stripe integration for live/test payments

### ❗ Planned but not completed
- AI generated summaries (Azure OpenAI)  
- Azure Cognitive Search  
- Text-to-speech generation  
- Push notifications / SignalR  

---

## Contributors
- **PollyPinkPro** (@PollyPinkPro)  
- **Philip** (@philip0000000)  
- **azadeh-k1** (@azadeh-k1)  
- **hanlilj** (@hanlilj)

---

## License
This project is created for educational purposes as part of the **Lexicon .NET Training Program (2025)**.  
Not intended for commercial use.








