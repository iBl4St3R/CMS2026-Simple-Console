# Nagrywanie i odtwarzanie lotu + tor na nagranej ścieżce

Eksperyment z 2026-11-29, sprawdzony w grze: nagranie 105,9 s / 5582 m, odtworzenie przeszło wszystkie 25 pierścieni, meta 1:40.18 bez kar.

## Pliki

- `flyrec.cs`: F3 nagrywanie start/stop (zapis `flightpath.csv` w tym folderze), F4 odtwarzanie start/stop.
- `skytrack_path.cs`: Sky Track z pierścieniami na ścieżce z `flightpath.csv` (pierwszy ok. 2,5 s po starcie, co max(45 m, długość/24), meta 5 m przed końcem). F10 restart, F6 HUD.
- `flycar.cs` (v3): pauza sterowania, gdy istnieje `__FlyReplay`; po odtwarzaniu przejmuje bieżący kurs i prędkość.
- `flightpath.csv`: `t;px;py;pz;rx;ry;rz;rw` (InvariantCulture), próbka co krok fizyki (50/s).

Kolejność: `flycar.cs`, `flyfx.cs`, `flyrec.cs`, nagranie F3, `skytrack_path.cs`, F4.

## Jak działa odtwarzanie

- Rigidbody zostaje dynamiczne (kinematyczne = gra i skrypty uznają, że gracz wysiadł): co krok `linearVelocity = (cel - pozycja) / dt` (limit 250 m/s), obrót przez `angularVelocity` z pełnym wzmocnieniem. Interpolacja Rigidbody daje płynny obraz, kamera auta działa normalnie.
- Pierwsze 2 s: przesunięcie i obrót od bieżącej pozycji auta do początku nagrania wygasają (SmoothStep), dlatego pierwszy pierścień stoi dopiero po 2,5 s.
- Na czas odtwarzania tworzy `__FlyCarFlying` (jeśli nie było), żeby `flyfx.cs` pokazywał efekty. Bez włączonego lotu (F9) grawitacja wraca po końcu i auto spada.

## Znane ograniczenia

- Pierścienie są na środku ścieżki z R = 7 m: przy niskim locie (1–5 m) dolna część wchodzi w ziemię. Pomysł: promień zależny od wysokości nad terenem.
- Kolizja w trakcie odtwarzania nie zatrzymuje auta na długo (prędkość liczona od celu), może dać skok.
