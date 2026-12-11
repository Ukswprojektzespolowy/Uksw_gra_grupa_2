# Dokumentacja C#

## `MapGenerator.cs`

- **`MapGenerator`**: Generuje początkowe i kolejne losowe segmenty trasy z przypisanych prefabrykatów.

- **`Start`**: Tworzy początkowe segmenty trasy przy starcie komponentu.

- **`SpawnInitialSegments`**: Spawnuje losowe segmenty trasy na pozycjach zdefiniowanych w .

- **`GetRandomSegment`**: Losuje i zwraca poprawny prefabrykat segmentu z .

- **`spawnSegment`**: Spawnuje losowy segment trasy w punkcie .

## `PlayerScript.cs`

- **`PlayerScript`**: Steruje ruchem postaci, trybem wejścia oraz reakcjami na triggery i przeszkody.

- **`PlayerAction`**: Określa dostępne akcje logiczne gracza.

- **`public`**: Definiuje powiązanie akcji gracza z klawiszem w trybie klawiaturowym.

- **`Start`**: Inicjalizuje komponenty, wysokość startową oraz referencje do i .

- **`ClampToStartHeight`**: Ogranicza pozycję Y do wysokości startowej i zeruje prędkość opadania przy ziemi.

- **`Update`**: Aktualizuje wysokość postaci, pobiera wejście i wykonuje wybraną akcję.

- **`ReadKeyboardAction`**: Zwraca akcję odpowiadającą wciśniętemu klawiszowi z listy .

- **`ReadPoseAction`**: Odczytuje aktualną pozycję z i mapuje ją na .

- **`ExecuteAction`**: Wykonuje akcję wskazaną przez .

- **`Jump`**: Wykonuje skok impulsem fizycznym po spełnieniu warunków czasu odnowienia i wysokości.

- **`OnTriggerEnter`**: Obsługuje wejście w trigger sekcji (SectionTrigger) lub kolizję z przeszkodą (obstacle).

- **`void`**: Wywołuje generowanie kolejnego segmentu trasy w .

- **`void`**: Obsługuje zderzenie z obiektem o tagu obstacle.

## `PoseClient.cs`

- **`PoseClient`**: Zarządza procesem CVModule.exe oraz dwukierunkową komunikacją UDP na loopbacku.

- **`Awake`**: Wczytuje konfigurację portów oraz inicjalizuje gniazda UDP do odbioru i wysyłki danych.

- **`Start`**: Uruchamia proces CVModule.exe, przekierowuje logi i wiąże go z Job Object.

- **`Update`**: Odbiera oczekujące pakiety UDP z pozycjami i aktualizuje .

- **`SendPositionFile`**: Wysyła do modułu CV nazwę pliku zbioru pozycji do załadowania.

- **`ReadConfigPort`**: Odczytuje numer portu z pliku konfiguracyjnego lub zwraca wartość domyślną.

- **`Cleanup`**: Zatrzymuje proces CVModule.exe, zwalnia uchwyt Job Object i zamyka gniazda UDP.

- **`AttachKillOnCloseJob`**: Przypisuje proces CVModule.exe do obiektu Job Object zamykającego go przy wyjściu.

## `RoadSegmentScript.cs`

- **`RoadSegmentScript`**: Przesuwa segment trasy wzdłuż osi Z i usuwa go po przekroczeniu ustalonej granicy.

- **`Update`**: Przesuwa segment w każdej klatce i niszczy go po osiągnięciu pozycji Z większej niż 20.
