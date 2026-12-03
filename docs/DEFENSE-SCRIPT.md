# 5–7 минуттық қорғау мәтіні

Сәлеметсіздер ме. Менің жобам — Qadam Campus студенттер каталогы. Week06-та іздеу, бес жолдық пагинация және қауіпсіз сурет жүктеу жасалды. Week07-та осы функцияларды Release режимінде тестіледім, екі нақты ақауды тауып түзеттім және жариялауға дайындық құжаттарын қостым.

Бірінші ақау — Students маршрутының толық интеграцияланбауы; 404 себебін тауып, controller, ViewModel және Razor Views қостым. Екінші ақау — ImageSharp build лицензия қатесі; Web және test жобаларындағы нұсқаны бірдей бекітіп, 24 тесттің бәрін өткіздім. Advisory ескертулерін жасырмай, production алдында тәуелділікті жаңарту қажет екенін жаздым.

Тесттер search, no-result, pagination, CRUD, Admin authorization, antiforgery, Identity lockout/logout және upload validation сценарийлерін қамтиды. Production режимінде ExceptionHandler, HSTS, HTTPS redirection және environment secrets қолданылады. Publish smoke test localhost-та жасалды, сондықтан public deployment деп мәлімдемеймін. Backup, migration және rollback тәртібі `docs/OPERATIONS.md` ішінде.

Қорытынды: код, тест, CI, скриншот, DOCX есеп және презентация бір репозиторийде; шектеулер ашық көрсетілген.
