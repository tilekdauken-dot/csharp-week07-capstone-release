# Release, backup және rollback

1. Release алдында `dotnet test Campus.slnx -c Release` және `dotnet publish` орындаңыз.
2. Production database файлын және upload каталогын timestamp-пен backup жасаңыз.
3. Migration-ды жоспарлап қарап, maintenance терезесінде `dotnet ef database update` орындаңыз.
4. Published folder-ді atomic каталогқа орналастырып, IIS/App Service қайта іске қосыңыз.
5. `/` және `/Students` smoke test жасаңыз, log-та exception жоқ екенін тексеріңіз.
6. Мәселе болса, traffic-ті алдыңғы published folder-ге қайтарып, database backup-ты қалпына келтіру жоспарын қолданыңыз.

Құпия мәндер `appsettings.json` немесе Git-ке жазылмайды. IIS-та No Managed Code және ASP.NET Core Module қолданылады.
