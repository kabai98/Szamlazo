# Eredeti feltöltött fájlok megőrzése

## Használat

A **Beállítások → Eredeti feltöltött fájlok megőrzése** kapcsoló weben és mobilon ugyanahhoz a fiókhoz tartozik, alapból kikapcsolt. Mindig a feltöltő feltöltéskor érvényes beállítása számít, közös kiadásnál is. Kikapcsoláskor a korábbi fájlok nem törlődnek.

A támogatott JPG/JPEG/JFIF, PNG, WEBP, TIFF, PDF, XLS, XLSX és CSV fájlokat eredeti bájtjaikkal, ZIP-be csomagolás nélkül őrizzük meg. A méretkorlát fájlonként 12 MB. A feldolgozó és megőrzéskor a fájlkiterjesztéshez tartozó formátumjel is ellenőrzött; a kliens által küldött MIME-típus nem határozza meg a tárolást.

Az előnézet jelzi a megőrzést. Véglegesen a jóváhagyott kiadások mentése köti a fájlt a személyes vagy közös körhöz. Egy táblázat több kiadása ugyanarra az egy eredetire hivatkozhat. Az eredeti bájtok a javított kiadási adatoktól függetlenül változatlanok maradnak.

## Tárolás és hozzáférés

- Privát gyökér: `<Storage:Directory>/originals/<azonosító első két karaktere>/<véletlen azonosító>.<kiterjesztés>`.
- Dockerben ez a meglévő `/data` kötet része. Helyben a beállított adatkönyvtárban található; a `data/` és `local-config/` Gitből kizárt.
- A valódi fájlnév csak adatbázis-metaadat. Fájlútvonalat sem a feltöltött név, sem a felhasználó neve nem képez.
- EF Core: `StoredDocuments`, nullable `Expenses.StoredDocumentId`, `AccountSettings.KeepOriginalFiles`.
- Az új beállítás hiánya egy régebbi kliens mentési kérésében megőrzi a korábban beállított értéket.
- A fájlt csak a feltöltő kapcsolhatja a kiadásaihoz; közös mentéshez ezen felül az aktuális háztartási jogosultság is szükséges. A célkör később nem módosítható.
- A mappa nem a `wwwroot` része, közvetlen HTTP-n nem érhető el. Hibás, nyilvános mappába mutató konfigurációval az indulás leáll.

A mentett fájl appból történő megnyitása, letöltése és külön törlése a következő `feature/receipt-attachments` lépés. Személyes fájlt ekkor csak a saját fiók, közös fájlt a háztartás aktuális tagjai érhetnek majd el.

## Életciklus

1. Kikapcsolt megőrzésnél nem készül eredeti fájl vagy metaadatrekord.
2. Sikeres, legalább egy sort adó feldolgozás után bekapcsolt megőrzésnél `Pending` rekord készül. A háttérben félbemaradt írást ez alapján is meg lehet találni.
3. Az előnézet a dokumentum azonosítóját a fejlécadatok és az importált sorok mellett is visszaadja. A kiadások és az `Attached` állapot egy adatbázis-tranzakcióban mentődnek.
4. Elvetéskor a kliens meghívja a `DELETE /api/import/{id}/original` végpontot. Ez csak a saját, még nem kiadáshoz kapcsolt feltöltést törölheti. Egy későn érkező elvetés nem törölhet sikeresen mentett bizonylatot.
5. Az elhagyott előnézet 24 óra után lejárt; ekkor már nem kapcsolható kiadáshoz. A takarítás induláskor és óránként, legfeljebb 100 rekordos adagban fut.
6. Az utolsó kapcsolódó kiadás törlése után az eredeti is takarítható. Más, ugyanahhoz a fájlhoz tartozó kiadás törlése önmagában nem törli a fájlt.

Törléskor előbb tartós `Deleting` állapot készül. Így megszakítás vagy fájlrendszerhiba után a takarítás újrapróbálható, és közben a fájl már nem kapcsolható új kiadáshoz. Leállított alkalmazás mellett a takarítás is áll; újraindításkor folytatódik.

## Migráció és mentés

Migráció: `AddOriginalDocumentRetention`. A régi beállítások és kiadások megmaradnak, a fájlmegőrzés alapértéke `false`, a dokumentumhivatkozás nullable. A `DatabaseSetup` a szokásos induláskor alkalmazza.

Biztonsági mentéshez az SQLite-adatbázist és az `originals/` könyvtárat együtt, konzisztens állapotban kell megőrizni. A Down migráció elveszíti a metaadatokat és kapcsolatokat, a fizikai fájlokat nem törli; megőrzött dokumentumok létrejötte után teljes adatmentésből történő visszaállítás javasolt.

Ellenőrzés: backend API/SQLite/fájlrendszertesztek az `OriginalUploadTests`, `OriginalRetentionMigrationTests` és `OriginalFilePolicyTests` osztályokban; webes kapcsoló és előnézet-elvetés Angular-tesztekkel. A tesztfájlok szintetikusak és ideiglenes mappákba kerülnek.
