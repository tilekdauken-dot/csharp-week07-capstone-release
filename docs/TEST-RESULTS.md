# Week07 тест нәтижелері

## Автоматты тест

`dotnet test Campus.slnx -c Release` нәтижесі: **24 passed, 0 failed**. GitHub Actions run `47064050439` те жасыл аяқталды.

`dotnet publish src/Campus.Web -c Release -o publish` сәтті аяқталды. Published assembly бөлек жергілікті процестен іске қосылып, `GET /` → HTTP 200 (3042 bytes), `GET /Students` → HTTP 200 (4377 bytes) қайтарды.

Негізгі сценарийлер: студенттер тізімі, іздеу және бос нәтиже, 5 жолдық пагинация, Details/Create/Edit/Delete, Admin-only access, antiforgery, Identity тіркелу/кіру/lockout/logout және файл валидациясы.

## 12 негізгі сценарий матрицасы

| ID | Сценарий | Күтілетін нәтиже | Нәтиже |
|---|---|---|---|
| T01 | Бос іздеу | толық тізім | PASS |
| T02 | Аты бойынша іздеу | сәйкестіктер | PASS |
| T03 | Мамандық бойынша іздеу | сәйкестіктер | PASS |
| T04 | Нәтиже жоқ | 0 және хабарлама | PASS |
| T05 | 1-бет пагинациясы | 5 жол | PASS |
| T06 | Келесі бет | OrderBy + Skip, іздеу сақталады | PASS |
| T07 | Admin Create | форма ашылады | PASS |
| T08 | Жарамсыз файл | ModelState, partial save жоқ | PASS |
| T09 | Details | профиль көрсетіледі | PASS |
| T10 | Student role Delete | 403/redirect | PASS |
| T11 | Admin Delete | antiforgery арқылы орындалады | PASS |
| T12 | Login lockout/logout | хабарлама және сессия жабылады | PASS |

## Браузерлік дәлел

Week06-пен бірдей код базасының осы Week07 көшірмесінде localhost-та алты сурет қайта қолданылды. Олар public deployment емес: `docs/screenshots/` және `docs/browser-results.json` нақты URL/күтілетін нәтижені көрсетеді.
