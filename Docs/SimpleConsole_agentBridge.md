# Agent Bridge: konsola dostępna dla agenta AI (pomysł)

> Dla repo `C:\Users\usmat\source\repos\CMS2026-Simple-Console`, docelowo `Docs/Design/agentBridge.md` (agent OXL nie ma prawa zapisu w tamtym repo, przenieś ręcznie).
> Stan: **POMYSŁ 2026-11-25**, od użytkownika, spisany przez agenta OXL na swoim przykładzie. Do decyzji i projektu w repo konsoli. Wzór z innej gry: `C:\Users\usmat\source\repos\StudioBridge` (Honey Select 2, `01 CORE OPTIONAL/HttpApiServer.cs` + `00 CORE/AuthGuard.cs`).

## 1. Problem

Dziś agent (Claude Code) bada grę tak:
1. pisze skrypt REPL w `Scripts/`, sprawdza kompilację,
2. prosi użytkownika: "odpal `runfile C:\...\probe_x.cs`",
3. użytkownik przełącza się do gry, wpisuje komendę, wraca i pisze "ok",
4. agent czyta `MelonLoader/Latest.log` grepem.

Jedna pętla to kilka minut i praca użytkownika. Przy porcie OXL na 2027 (2026-11-25) było ich kilkanaście: API auta, silniki, katalog, paczki, potem każda komenda testowa (`oxl_market`, `oxl_deliver`, `oxl_items`). Agent nie widzi też UI: o tym, że dolny wiersz strony nie mieści się na ekranie, wie tylko ze słów użytkownika.

## 2. Pomysł

Simple Console wystawia **lokalny port dla agenta** (opcja, domyślnie wyłączona). Gdy jest włączony, agent sam wysyła komendy i skrypty do działającej gry i dostaje wynik w odpowiedzi, bez udziału użytkownika.

Podział pracy:
- **Użytkownik:** uruchamia grę przez Steam (start z exe daje błąd MelonLoadera, więc agent gry nie uruchomi), przechodzi menu, wczytuje zapis, włącza Agent Bridge (albo ma go włączonego w configu) i pisze agentowi "jestem w grze".
- **Agent:** czeka (`/status`), potem sam testuje: komendy, skrypty, odczyt stanu, zrzuty ekranu. Użytkownika potrzebuje tylko do rzeczy, których nie zrobi kodem (ocena "czy to ładnie wygląda", restart gry po przebudowie DLL).

## 3. Bezpieczeństwo (warunek konieczny)

1. **Domyślnie wyłączone.** Włączenie tylko świadomie: przełącznik w panelu Config albo komenda `agent_bridge on`.
2. **Ostrzeżenie przy włączaniu** (angielski, w konsoli i w oknie potwierdzenia): "Agent Bridge opens a local control port. While it is on, any program on this computer that has the access token can run commands and C# code in your game. Turn it off when you are done." Przycisk potwierdzenia, nie samo kliknięcie.
3. **Tylko `127.0.0.1`**, nigdy `+`/LAN (inaczej niż StudioBridge, który próbuje `http://+:port`). Gra nie jest dostępna z innych komputerów.
4. **Token:** losowy przy każdym włączeniu, zapisany w `Mods/CMS2026SimpleConsole/agent_token.txt`; każde żądanie z nagłówkiem `X-Agent-Token`. Agent czyta plik z dysku (ten sam komputer). Strona w przeglądarce ani proces bez dostępu do pliku nic nie zrobi (wzór `AuthGuard.cs`).
5. **Widoczny znacznik**, gdy port jest otwarty: np. "AGENT LINK ON" w tytule konsoli. Każde żądanie trafia do logu konsoli (`[AGENT] > komenda`), więc użytkownik widzi, co agent robi.
6. Opcja "wyłącz po zamknięciu gry" (domyślnie tak): następne uruchomienie znowu zamknięte.
7. Limity: rozmiar żądania (np. 256 KB), czas wykonania (np. 30 s), jedno żądanie naraz.

## 4. Czego potrzebuje agent (na przykładzie pracy nad OXL)

| Endpoint | Co robi | Do czego było potrzebne |
|---|---|---|
| `GET /status` | Wersja konsoli, scena (np. `garage`), czy gracz jest w grze, czas gry, lista modów, czy REPL gotowy. | Czekanie, aż użytkownik wejdzie do garażu ("czekam, aż wejdziesz do gry"). |
| `POST /command` | Komenda konsoli (to, co gracz wpisuje), np. `oxl_market parts`. Odpowiedź: wszystko, co komenda wypisała (`Print`). | Komendy testowe OXL i BlastCoreOS (`oxl_items`, `bcos_bank_status`) bez proszenia o wpisanie. |
| `POST /eval` | Ciało skryptu REPL w treści żądania (jak `runfile`, bez pliku). Odpowiedź: wyjście `Print`, błędy kompilacji z numerami linii, wyjątek. | Każdy `probe_*.cs`: API auta, silniki, katalog, przesyłki. Wynik od razu. |
| `POST /runfile` | Ścieżka do `.cs` (tylko z repozytoriów użytkownika). | Skrypty zostają w repo jako dokumentacja badań. |
| `GET /log?since=N` | Linie logu od numeru N (bufor w pamięci, z kursorem). | Logi modów (`[OXL:ITEMS]`, `[BlastCoreOS:BANK]`) bez czytania całego pliku. |
| `GET /screenshot` | PNG ekranu gry (opcjonalnie zmniejszony). | Ocena UI: czy strona mieści się na ekranie, czy znaczek "Stock photo" jest widoczny. |
| `POST /wait` | Czekaj na warunek (scena, upływ czasu gry, linia w logu), z limitem. | "Poczekaj do godziny dostaw i sprawdź paczkę" bez odpytywania co sekundę. |

Później, jeśli pierwsza wersja się sprawdzi:
- **Wejście:** klik w punkt ekranu / klawisz (testy UI bez gracza). Ryzykowne, osobny przełącznik.
- **Zapis i wczytanie gry:** agent sam przywraca stan po teście, który coś zmienia ("zapisz grę przed").

Ograniczenie, którego Bridge nie usunie: **mod przebudowany w VS wymaga restartu gry** (IL2CPP, DLL ładowana raz). Agent prosi o zamknięcie gry, buduje, użytkownik uruchamia przez Steam. Bridge może mieć `POST /quit` (zamknięcie gry na prośbę agenta, z zapisem).

## 5. Jak to wygląda po stronie agenta

Agent ma Bash, więc wystarczy `curl`:

```
TOKEN=$(cat "C:/Program Files (x86)/Steam/steamapps/common/Car Mechanic Simulator 2026 Demo/Mods/CMS2026SimpleConsole/agent_token.txt")
curl -s -H "X-Agent-Token: $TOKEN" http://127.0.0.1:7891/status
curl -s -H "X-Agent-Token: $TOKEN" --data-binary @Scripts/probe_market.cs http://127.0.0.1:7891/eval
curl -s -H "X-Agent-Token: $TOKEN" -d "oxl_items parts" http://127.0.0.1:7891/command
```

Odpowiedź JSON: `{ "ok": true, "output": ["..."], "errors": [], "ms": 12 }`. W repo modów: skrypt `Scripts/game.sh` (status / cmd / eval / shot) i wpis w `.claude/settings.json` zezwalający na `curl` tylko do `127.0.0.1:7891`. W `CLAUDE.md` każdego repo: "jeśli `/status` odpowiada, testuj sam; jeśli nie, poproś o włączenie Agent Bridge".

## 6. Gdzie w kodzie konsoli (szkic)

- Nowy plik `AgentBridge.cs`: `HttpListener` na `http://127.0.0.1:{port}/` w osobnym wątku; żądania do kolejki; **wykonanie na głównym wątku** w `Update` `DevConsoleComponent` (Unity API i REPL tylko tam); odpowiedź przez `TaskCompletionSource` z limitem czasu.
- Przechwytywanie wyjścia: w czasie żądania `Print` (i `ConsoleAPI.Print` modów) dopisuje też do bufora żądania.
- `/command` = istniejące `ExecuteCommand(string)`; `/eval` = istniejący `ReplEvaluator` z treścią zamiast pliku.
- `/screenshot`: `ScreenCapture.CaptureScreenshotAsTexture()` na końcu klatki, `EncodeToPNG`.
- Config: `agent_bridge_enabled` (false), `agent_bridge_port` (7891), `agent_bridge_off_on_exit` (true).
- Panel Config: przełącznik z ostrzeżeniem z 3.2. Tytuł okna ze znacznikiem z 3.5.

## 7. Osobne okno czy obecna konsola?

Wystarczy **obecna konsola**: Bridge nie potrzebuje własnego UI poza przełącznikiem, znacznikiem i wpisami `[AGENT]` w logu. Osobna nakładka byłaby potrzebna tylko, gdyby użytkownik chciał widzieć działania agenta bez otwierania F7 (mały pasek "AGENT: running probe_market.cs").

## 8. Etapy (propozycja)

1. `/status`, `/command`, `/eval`, `/log`, token, ostrzeżenie, domyślnie wyłączone. To usuwa większość próśb "odpal i daj znać".
2. `/screenshot`, `/wait`, `/runfile`, `/quit`.
3. Wejście (klik, klawisz), zapis i wczytanie gry, za osobnym przełącznikiem.

## 9. Pytania do użytkownika

1. Port i nazwa: `7891`, "Agent Bridge"?
2. Czy `/eval` (dowolny kod C# w grze) w pierwszym etapie, czy na początku tylko komendy konsoli?
3. Czy Bridge ma być w publicznej wersji konsoli na Nexusie (wyłączony, z ostrzeżeniem), czy tylko w wersji deweloperskiej?
