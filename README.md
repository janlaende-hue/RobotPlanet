# RobotPlanet

## Valitud rakenduse eesmärk

Valisin maailma Robot Planet. Rakenduses saab luua erinevaid roboteid, kellel on erinevad tööülesanded ja crazyactionid. Projekti eesmärk oli harjutada objektorienteeritud programmeerimist, kasutades pärilust, liideseid, polümorfismi ja WPF kasutajaliidest.

## Robotite tüübid:

- CleanerBot
- ExplorerBot
- RepairBot
- GuardBot
- BuilderBot (Kaasüliõpilase lisatud)

## Käivitamisjuhend

1. Ava Visual Studio
2. Veendu, et WPF oleks startup projekt.
3. Käivita Projekt (F5)
4. Sisesta roboti nimi.
5. Vali roboti tüüp
6. Vajuta "Add Robot"
7. Vali Robot nimekirjast
8. Kasuta erinevaid tegevusnuppe, et erinevaid tegevusi teha.

## Klassihierarhia ja liidesed

### Robot
- CleanerBot
- ExplorerBot
- RepairBot
- GuardBot
- BuilderBot

### Liidesed

**Iscan**
- Laseb Robotitel skaneerida.
- Rakendub ExplorerBotile ja GuardBotile

**Irepair**
- Võimaldab robotil parandada.
- Rakendub ainult RepairBotile

**Ichargeable**
- Võimaldab robotitel laadida.
- Rakendub kõikidele robotitele.

## CrazyAction tegevused ja olekureeglid

**CleanerBot**
- Koristab terve planeedi ära.

**ExplorerBot**
- Uurib kogu planeedi läbi.

**RepairBot**
- Kogemata uuendab iseennast.

**GuardBot**
- Jääb tööl magama (Kui Akut ei ole)
- Arreteerib müügiautomaadi (Kui akut on)

**BuilderBot**
- Ehitab banaanikujuliselossi kuule.

### Olekureeglid

- Roboti nimi ei tohi olla tühi
- Aku väärtus peab olema vahemikus 0-100
- Aku muutub ainult roboti tegevuse kaudu, crazyaction seda ei võta.
- Vigased sisendid ei muuda olemasolevat olekut.

## Kontrollitud kasutusjuhud
1. Uue roboti lisamine nime ja tüübi valimisega.
2. Roboti töötegevuse käivitamine nupuga TASK
3. Roboti laadimine nupuga CHARGE.
4. Roboti Crazy Actioni tegevuse käivitamine.
5. Roboti eemaldamine.
6. Skaneerimine robotitega, kes toetavad Iscan liidest.
7. Parandamine robotitega, kes toetavad Irepair liidest.
8. Kontrollisin, et robotid saaksid kasutada ainult neid tegevusi, mille jaoks neil vastav liides olemas on.

## Valitud WPF UI element

**Valisin ProgressBari.**

ProgressBar näitab valitud roboti aku taset visuaalselt ning teeb aku muutuste jälgimise lihtsamaks.

## Maailma salvestamine ja laadimine

Rakendus oskab maailma salvestada ja laadida JSON-i, XML-i ja LocalDB andmebaasi.

Iga roboti kohta salvestatakse:
- ID
- tüüp
- nimi
- aku tase
- rühm

Salvestamiseks kasutatakse eraldi DTO klasse (`WorldDto` ja `RobotDto`).
Kõik salvestusviisid kasutavad sama liidest `IWorldStorage`:
- `JsonWorldStorage`
- `XmlWorldStorage`
- `SqlWorldStorage` (LocalDB)

Rakenduses saab salvestusviisi muuta rippmenüüst.

Kui laaditav fail on vigane, kuvatakse veateade ja senine maailm jääb alles.

## LocalDB käivitusjuhend

**Eeldused**
- Visual Studio Installerist peab olema paigaldatud **SQL Server Express LocalDB**.
- Kontrolli terminalis käsuga `sqllocaldb info`, et olemas oleks `MSSQLLocalDB`.
- NuGet pakett `Microsoft.Data.SqlClient` (laetakse automaatselt buildimisel).

**Andmebaasi ja tabelite loomine**
- Rakendus loob esimesel salvestamisel ise andmebaasi `RobotPlanetDb` ja tabelid:
  - `RobotGroups` (Id, Name)
  - `Robots` (Id, Name, RobotType, Battery, GroupId → RobotGroups.Id)

**Ühenduse seadistus**
- Ühendus on failis `SqlWorldStorage.cs`:
  `Server=(localdb)\MSSQLLocalDB;Database=RobotPlanetDb;Trusted_Connection=True;`
- Andmeid saab vaadata Visual Studios: View → SQL Server Object Explorer → (localdb)\MSSQLLocalDB → RobotPlanetDb → Tables.

# RobotPlanet – Kodutöö 07 (EF Core)

## EF Core
- Maailm, MVVM ja vanad võimalused (robotid, reaktsioonid, JSON/XML, simulatsioon) jäid alles.
- Lisatud `EfWorldStorage`, mis kasutab sama lepingut `IWorldStorage` nagu JSON, XML ja ADO.NET.
- Salvestatakse roboti ID, konkreetne tüüp, aku ja grupp.
- Vaikimisi kasutatakse EF Core'i, argumendiga `--ado` ADO.NET-i. Valik tehakse DI kaudu `App.xaml.cs`-s.

## Päriluse kaardistus: TPH
Kõik robotid on ühes tabelis `Robots`, tüüp on veerus `RobotType`:

| Name | Battery | RobotType |
|------|---------|-----------|
| Max  | 80      | GuardBot  |
| Tax  | 100     | MinerBot  |

Minu mudelis on kõik andmed baasklassis `Robot`. GuardBot, MinerBot jt erinevad ainult
käitumise poolest (Scan, Repair, CrazyAction), seega pole vaja eraldi tabeleid.

## LocalDB seadistamine
1. LocalDB tuleb Visual Studio Installerist ("Data storage and processing").
2. Kui vana `RobotPlanetDb` on olemas, kustuta see (Server Explorer → Delete).
3. Package Manager Console (Default project: RobotPlanet):
   `Update-Database`
4. Luuakse `RobotPlanetDb` tabelitega `Robots` ja `RobotGroups`.
   Migratsioon on kaustas `Services/Storage/EfCore/Migrations`.

## Salvestamine ja laadimine
- Robotid, grupid ja grupikuuluvus salvestatakse ühes transaktsioonis. Vea korral jääb vana seis.
- Laadimisel tulevad robotid õige tüübiga tagasi, lisatakse `Repository<Robot>` hoidlasse
  ja reageerivad üksteisele nagu enne.

## SOLID (enne ja pärast)
- **Enne:** ViewModel lõi ise `new JsonWorldStorage()` ja kontrollis `is SqlWorldStorage`.
- **Pärast:** ViewModel saab `IStorageFactory` DI kaudu ega tea, kas töötab EF või ADO.NET.

## DDD
- **Reegel:** aku on alati 0–100. Seda kaitsevad `Robot.Work()`, `Robot.Charge()` ja konstruktor.
- **Entiteet:** `Robot`, sest tal on oma ID.
- **Väärtusobjekt:** `GroupName`, mis on muutumatu ega tohi olla tühi.
- **Agregaadi piir:** iga `Robot` on oma agregaat. Akut ja gruppi saab muuta ainult tema
  meetoditega (`Work`, `Charge`, `ChangeGroup`), mitte väljastpoolt.
- ViewModelis pole SQL-i, EF-i konfiguratsiooni ega reeglite koopiaid.

## Kaasüliõpilase panus

**Kaasüliõpilane:** Alger Bronzov

**Issue:** https://github.com/janlaende-hue/RobotPlanet/issues/1#issue-5762212153

**Pull Request:** https://github.com/janlaende-hue/RobotPlanet/pull/2#issue-5784117946

## AI kasutamine

Kasutasin projekti tegemisel CoPilotit. Ma kasutasin AId peamiselt errorite parandamisel ning mõnede Githubi funktsioonide õppimisel. Koodi kontrollisin ise, tegin vajalikud muudatused ning testisin rakendust enne lõplikku esitamist.
