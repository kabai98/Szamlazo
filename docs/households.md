# Háztartások és közös költések

A webes **Háztartások** menüben létrehozható és átnevezhető egy háztartás. Egy fiók több háztartásba is beléphet. A létrehozó automatikusan tulajdonos lesz. A nézetválasztó a személyes és a kiválasztott háztartás kiadásait külön kezeli.

## Jogosultságok

| Művelet | Tulajdonos | Tag | Megtekintő |
| --- | --- | --- | --- |
| Közös kiadások, termékek, grafikonok megtekintése | Igen | Igen | Igen |
| Új közös kiadás, import mentése | Igen | Igen | Nem |
| Saját közös kiadás szerkesztése, törlése | Igen | Igen | Nem |
| Más tag közös kiadásának szerkesztése, törlése | Igen | Nem | Nem |
| Havi közös költségkeret beállítása | Igen | Igen | Nem |
| Átnevezés, meghívás, tagok és szerepkörök kezelése | Igen | Nem | Nem |
| Kilépés | Másik tulajdonos megléte esetén | Igen | Igen |

A hozzáférést minden backendművelet újra ellenőrzi. Az utolsó tulajdonos nem távolítható el és nem fokozható le. A tagsági változtatások és a közös adatok írása SQLite-tranzakcióban történik. Legfeljebb 100 tag és 20 aktív meghívó tartozhat egy háztartáshoz.

## Meghívás

Tulajdonosként válassz tag vagy megtekintő szerepkört, majd készíts meghívólinket. A link hét napig érvényes és egyszer használható; az eredeti token csak létrehozáskor látható, az adatbázisba SHA-256 hash kerül. A token a webes URL fragmentjében van, így nem kerül a kérés útvonalába. A linket kézzel kell elküldeni; nincs e-mail-küldés vagy e-mail-címhez kötött meghívás.

A címzett bejelentkezve, külön megerősítéssel csatlakozik. A meghívó a tagság létrehozásával egy tranzakcióban válik felhasználttá. Aktív meghívó visszavonható.

## Személyes és közös adatok

A korábbi kiadások személyesek maradnak. Új kiadásnál vagy import mentésekor kiválasztható a cél; mentett kiadást nem lehet utólag másik körbe áthelyezni. A szerkesztő megőrzi a megnyitáskor rögzített célt. Kilépés után a korábbi közös kiadások megmaradnak a háztartásban, de a kilépő már nem fér hozzájuk.

A havi keret, grafikonok és termékszűrés mindig a kiválasztott körre vonatkoznak. Közös tételnél látszik a rögzítő. A választó az első 50 háztartást kínálja; a lapozható kezelőből bármelyik megnyitható. Új bejelentkezéskor és újratöltéskor személyes nézettel indulunk.

## Kód és API

- Domain: `backend/Domain/Entities/Household*`, `HouseholdPermissions`, `Enums/HouseholdRole`.
- Application: `Households/`, `Contracts/IHousehold*`, `Dtos/HouseholdDtos`.
- Infrastructure: `Persistence/Households/`, `AddHouseholdSharing` migráció.
- API: `/api/households`, `/{id}/members`, `/{id}/invitations`, `/invitations/accept`.
- Közös könyvelés: `/api/households/{id}/dashboard?month=2026-12`, `/expenses`, `/budget`.
- Web: `web/src/app/features/households/`, `core/household-*`.

## Migráció és visszaállítás

Az `AddHouseholdSharing` új táblákat és nullable `Expenses.HouseholdId` oszlopot ad hozzá. Az induláskor a `DatabaseSetup` alkalmazza. Meglévő adatbázis frissítése előtt készíts SQLite backupot. A migráció nem osztja meg a korábbi adatokat.

A Down migráció eltávolítja a háztartási táblákat és a megosztás jelölését. Közös adatok létrejötte után ne használd visszaállításra: a kapcsolatok elvesznének. Ilyenkor a frissítés előtti teljes backupot és a hozzá tartozó alkalmazásverziót kell együtt visszaállítani.

A háztartási funkció most a weben érhető el. Az [opcionális eredetifájl-megőrzés](original-files.md) a feltöltő beállítását követi; közös mentéskor a dokumentum a háztartáshoz kapcsolódik. A mobilos háztartási bekötés, a bizonylatok megnyitása/letöltése és az OCR finomítása külön fejlesztés.
