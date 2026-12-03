# Week07 — жобаны тестілеу, жөндеу және жариялауға дайындау

Бұл репозиторий Week06 жобасының тәуелсіз Release нұсқасы. Мұнда MVC CRUD, Identity/Role, іздеу, пагинация, қауіпсіз сурет жүктеу, автоматты тесттер және жариялауға арналған операциялық құжаттама бар.

## Тексерілгені

- `dotnet test Campus.slnx -c Release` — 24/24 тест өтті.
- `dotnet publish src/Campus.Web -c Release` — publish артефактісі жасалды.
- Жергілікті published assembly smoke test: `/` және `/Students` маршруттары тексерілді.
- `docs/screenshots/` ішінде алты браузерлік дәлел бар; бұл public deployment емес, localhost дәлелі.
- CI: `.github/workflows/dotnet.yml` restore → Release build → test орындайды.

## Release іске қосу

Құпия мәндер кодқа жазылмайды. Production ортасында `ConnectionStrings__DefaultConnection`, `SeedAdmin__Email` және `SeedAdmin__Password` environment variable/User Secrets/secret store арқылы беріледі.

```powershell
dotnet restore
dotnet test Campus.slnx -c Release
dotnet publish src/Campus.Web -c Release -o .\publish
$env:ASPNETCORE_ENVIRONMENT='Production'
$env:ConnectionStrings__DefaultConnection='Data Source=C:\data\campus.db'
dotnet .\publish\Campus.Web.dll
```

IIS үшін `web.config` publish кезінде жасалады және ASP.NET Core Module қолданылады. Hosting алдындағы backup, migration және rollback қадамдары `docs/OPERATIONS.md` ішінде берілген. Қоғамдық серверге жалған deployment уәдесі жасалмайды.

## Шектеу

ImageSharp 3.1.12 нұсқасы осы оқу ортасында лицензиялық build қатесін айналып өту үшін бекітілді, бірақ `dotnet restore` advisory ескертулерін шығарады. Бұл шектеу `docs/QUALITY-AUDIT.md` және есепте ашық көрсетілген; production алдында қолдау көрсетілетін қауіпсіз image decoder нұсқасына жаңарту қажет.

## Есеп пен қорғау

- `docs/reports/Beksultan_Askar_ISK-241_Week07_Report.docx`
- `docs/DEFENSE-SCRIPT.md`
- `presentation/Week07_Project_Defense.pptx`
- `docs/DEBUGGING-REPORT.md`
