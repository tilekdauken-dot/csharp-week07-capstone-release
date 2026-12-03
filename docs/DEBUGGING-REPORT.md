# Жөндеу есебі

## Ақау 1 — Students беті 404

Бақылау: бастапқы scaffold-та `/Students/Create` және `/Students/Details/1` маршруттары болмады. Себеп: controller, form ViewModel және Razor Views толық көшірілмеген.

Түзету: `StudentsController`, `StudentForm`, `Views/Students/*` және directory CSS қосылды. Қайта тексеруде маршруттар 200 күйімен ашылып, browser evidence сақталды.

## Ақау 2 — Release build лицензиялық қатесі

Бақылау: ImageSharp 3.2.1 кезінде `No Six Labors license found` қатесі шықты. Себеп: оқу ортасындағы package/runtime сәйкессіздігі.

Түзету: Web және test project-терінде ImageSharp 3.1.12 нұсқасы бірдей бекітілді. Нәтижесінде `dotnet test` 24/24 өтті. Қалған advisory ескертулері жасырылмады және production remediation ретінде жазылды.

## Ақау 3 — publish smoke boundary

Бақылау: production HTTPS redirection HTTP smoke request-ті redirect етеді. Бұл ақау емес, қауіпсіздік саясаты. Smoke test redirect-ті күтілетін нәтиже ретінде тексереді; нақты hosting-та TLS certificate және HTTPS binding қажет.
