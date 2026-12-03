# Week07 сапа аудиті

## Дәлелдер

1. Release build және 24 интеграциялық/функционалдық тест сәтті.
2. Search, stable pagination, upload validation, Identity lockout, Admin authorization және antiforgery сценарийлері тексерілді.
3. Published assembly localhost smoke test-тен өтті.
4. Production pipeline ExceptionHandler, HSTS және HTTPS redirection қолданады; толық exception тек log-та қалады.
5. Құпиясөздер репозиторийге қосылмайды, орта айнымалылары арқылы беріледі.

## Қауіп/шектеу

ImageSharp 3.1.12 advisory ескертулер береді. Бұл оқу жұмысының өлшемі мен decode/pixel қауіпсіздігін көрсету үшін қалдырылды; жария production-да тәуелділікті жаңарту және қайта скан жасау міндетті.

## Шынайы түзетілген ақаулар

- Бастапқы scaffold-та Students маршрутының controller/view интеграциясы болмағандықтан `/Students/Create` 404 болды. Controller, ViewModel және Views қосылғаннан кейін қайта тест өтті.
- ImageSharp 3.2.1 build кезінде лицензия қатесін берді. Нұсқа 3.1.12-ге бекітіліп, test project-ке бірдей нұсқа қосылғаннан кейін Release build/test аяқталды.
