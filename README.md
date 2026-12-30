# JustCook

**A smart meal planning web application** that helps households organize recipes, plan weekly meals, build grocery lists and track cooking history, with a rotation engine that suggests what to cook next based on recency and preference.

**Live demo:** [justcook.up.railway.app](https://justcook.up.railway.app/)

<!-- Screenshots: add 2-3 images here (meal planner calendar, recipe list, grocery list), e.g.
![Meal planner](docs/screenshots/planner.png)
-->

---
## Built with AI-assisted development

I built JustCook with **Claude Code** as a coding partner: planning features, generating first drafts, writing tests and reviewing changes, with every change reviewed by me before merging. Each feature was developed on its own branch and merged through a pull request.

---
## Why I built it

JustCook started as my own household problem: deciding what to cook every week, without repeating the same few meals or forgetting the ones we like. I looked at existing meal planners and found a gap in how real families plan, which led to a **rotation-first** design. The recommendation engine uses simple rule-based scoring so its results stay predictable and fast, and the codebase follows Clean Architecture so each layer stays easy to test and change.

---

## Features

### Recipe Management
- Full CRUD for personal recipes with ingredients, instructions and custom tags
- Track cooking history: cook count and last cooked date per recipe
- Filter and search recipes by tags

### AI Recipe Import
- Paste a recipe from anywhere and **Claude** fills in the form: name, times, servings, steps and ingredients
- Nothing is saved until the user reviews the result and clicks Save
- Built to be safe and low-cost:
  - **Structured output** maps the reply to a typed C# DTO, which is then checked against form and database limits
  - Pasted text is treated as data, so instructions hidden in it are ignored
  - The API key stays on the server, and only signed-in users can import
  - Input and output caps, no automatic retries, and limits of 10 imports per user per hour and 50 per day overall
  - Each import costs a fraction of a cent on Claude Haiku

### Intelligent Meal Planning
- Generate weekly meal plans automatically using a **rotation-aware scoring algorithm**
- Scoring considers:
  - **Recency:** recipes not cooked or planned in 14+ days score highest
  - **Novelty:** brand-new recipes (never cooked) get a mid-range boost
  - **Popularity:** frequently cooked recipes receive a small extra weight
- **Tag-based quotas:** allocate meal plan slots by category (e.g. 2 vegetarian, 1 dessert)
- Preview generated plans before saving
- **Monthly calendar view** with **drag-and-drop** editing from a recipe sidebar

### Grocery List
- Builds a shopping list from the week's planned recipes
- Combines matching ingredients and units across recipes into one total
- Flags pantry staples so they're easy to skip

### Tag System
- Create and manage custom tags (e.g. "quick", "vegetarian", "high-protein")
- Associate multiple tags per recipe
- Tags are per-user and drive meal plan slot allocation

### Authentication
- Sign in with **Google** via Firebase Auth
- **reCAPTCHA v3** bot protection on sign-in
- The API issues its own **JWT** after verifying the Firebase token
- New users are automatically set up with starter recipes
- Profile synced from the provider (name, photo, email)

---

## Tech Stack

### Frontend
| Technology | Version | Purpose |
|---|---|---|
| Angular (standalone components) | 19.2 | SPA framework |
| Angular Material + CDK | 19.2 | UI components, drag-and-drop |
| AngularFire | 19.2 | Firebase SDK integration |
| Firebase JS SDK | 12.x | Auth provider |
| RxJS + Angular signals | 7.8 | Reactive state and data streams |
| TypeScript | 5.7 | Type-safe JavaScript |

### Backend
| Technology | Version | Purpose |
|---|---|---|
| ASP.NET Core Web API | 10.0 | REST API framework |
| C# | 14 | Application language |
| Entity Framework Core | 10.x | ORM / database access |
| PostgreSQL (Npgsql) | 10.x | Relational database |
| FirebaseAdmin SDK | 3.5 | Server-side token verification |
| JWT Bearer Auth | 10.0 | Stateless API security |
| AutoMapper | 12.x | DTO ↔ entity mapping |
| Anthropic C# SDK (Claude Haiku 5.5) | 13.x | AI recipe import |
| Swagger / OpenAPI | 10.x | API documentation |
| xUnit + Moq | 2.x / 4.x | Unit testing |

### Infrastructure & Deployment
| Technology | Purpose |
|---|---|
| Docker (multi-stage build) | Containerized production image |
| Railway | Cloud hosting, auto-deploy from GitHub |
| Firebase | Authentication and identity |
| Google reCAPTCHA v3 | Bot protection |

---

## Architecture

The backend follows **Clean Architecture** with strict layer separation. (The backend projects keep the app's original working name, *RecipeVault*.)

```
RecipeVault.Core            → Domain entities & repository interfaces (no dependencies)
RecipeVault.Application     → Business logic, services, DTOs
RecipeVault.Infrastructure  → EF Core, PostgreSQL, Firebase and Claude integration
RecipeVault.API             → ASP.NET Core controllers, DI composition root
RecipeVault.Tests           → xUnit unit tests for services, controllers and repositories
```

The frontend is organized by feature:

```
src/app/
├── core/        → Auth guards, HTTP interceptors, services and models
├── features/    → Recipes, Meal Planner, Shop, Tags, Landing, About (each self-contained)
├── layouts/     → Shell and navigation components
└── shared/      → Reusable components and utilities
```

---

## Local Development

### Prerequisites
- .NET 10 SDK
- Node.js 22+
- PostgreSQL 15+
- A Firebase project with Google sign-in enabled
- A Google reCAPTCHA v3 site

### Configuration

Keep secrets out of source control. For local development, set these in `backend/RecipeVault.API/appsettings.Development.json` (git-ignored) or as environment variables:

| Setting | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection string |
| `Jwt:Key` | Signing key for API tokens (long random string) |
| `RecaptchaV3:SecretKey` | reCAPTCHA v3 secret key |
| `Firebase:ProjectId` | Firebase project ID |
| `Firebase:ServiceAccountPath` | Path to the Firebase service account JSON |
| `Anthropic:ApiKey` | Claude API key for recipe import (or set the `ANTHROPIC_API_KEY` environment variable). Without it, only recipe import is unavailable |

The AI model and import limits are set in the `Anthropic` section of `appsettings.json`.

The frontend reads its Firebase web config and reCAPTCHA site key from `frontend/src/environments/`.

### Backend

```bash
# From /backend
dotnet restore
dotnet ef database update --project RecipeVault.Infrastructure --startup-project RecipeVault.API
dotnet run --project RecipeVault.API
```

API runs at `http://localhost:5000`. Swagger UI is available at `/swagger`.

### Frontend

```bash
# From /frontend
npm install
ng serve
```

App runs at `http://localhost:4200`.

---

## Running Tests

```bash
# From /backend
dotnet test
```

Unit tests cover the recipe, tag and meal plan services and controllers (with mocked dependencies), the recipe repository (EF Core in-memory provider) and the AutoMapper profiles.

---

## Deployment

The application ships as a single Docker container:

1. Angular is built (`ng build --configuration production`) and output to `wwwroot/`
2. ASP.NET Core serves both the API routes and the Angular SPA
3. Railway builds the Dockerfile on every push to `main` and redeploys automatically

```bash
docker build -t justcook .
docker run -p 8080:8080 justcook
```

---



## Repository

[github.com/sreemyhre/JustCook](https://github.com/sreemyhre/JustCook)
