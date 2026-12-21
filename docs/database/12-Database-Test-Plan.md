# Plan de acceptanță SQL Server

Scenarii propuse, fără execuție pe date reale. Creează ulterior o bază efemeră separată per suită, aplică migrarea și seedul de două ori pentru testarea seedului. Folosește două conexiuni independente sincronizate la barieră pentru concurență. Compară rezultatele și cu providerul MockData, inclusiv tests/DnDGame.Tests/API/ArenaIntegrationTests.cs și Engine/Turn/TurnEngineTests.cs.

|Nr.|Acțiune|Rezultat cerut|
|---|---|---|
|1|Înregistrare cu aceeași adresă normalizată în două cereri|Un singur cont|
|2|Login valid apoi parolă greșită|Cookie numai la succes, hash absent din răspuns|
|3|Creează toate cele 16 combinații pe conturi separate|Toate atributele în limite, al doilea erou pe cont respins|
|4|Construiește starter pentru fiecare clasă|20 copii distincte, câte 4 din fiecare definiție|
|5|Pornește Arena fără date de poveste|EnemyId din rotație, inițiativă rezolvată o dată|
|6|Joacă o carte și recitește|Revizie +1, energie debitată o dată, GUID scos din mână|
|7|Repornește API, autentifică și reia|Aceeași stare, următoarea comandă funcționează|
|8|Salvează Burn și Weak cu durate diferite|Aceleași ținte și stive, expirare la momentul corect|
|9|Compară ordinea tuturor zonelor și următoarea carte|Nicio duplicare și nicio reamestecare|
|10|Două comenzi de finalizare prin Burn|O recompensă, o singură plată și un upgrade|
|11|XP traversează două praguri|XP cumulativ păstrat și puncte pentru ambele niveluri|
|12|Deblocare validă, repetată, clasă greșită și ciclu indirect|Doar prima validă, debit unic, catalog ciclic respins|
|13|Cumpără și vinde cu linii duplicate|Total corect, sold și stoc nenegative|
|14|Echipează arma altui erou apoi una proprie|Prima respinsă, bonus numai la a doua|
|15|Ultima poțiune la HP maxim apoi după damage|Cantitate 1 apoi 0, fără consum suplimentar|
|16|Două acțiuni cu aceeași versiune|Una se aplică, cealaltă primește conflict sau rezultat idempotent|
|17|Cont B încearcă GET, log și mutație pe lupta A|Fără date sau modificări, aceeași eroare ca la ID inexistent|
|18|Înlocuiește lupta, repetă cererea veche|Un abandon și exact o luptă activă|
|19|Joacă în zonele 6 și 7|Progres și mâini independente, aceeași hartă nu admite două dueluri active|
|20|Injectează eroare între debit și inserarea obiectului|Rollback complet, inclusiv bonul|
|21|Importă profil cu victorii istorice de două ori|Contoare corecte fără replată, fără duplicări|
|22|Eroi diferiți cu același CardId|Upgrade vizibil numai pe CopyId recompensat|
|23|Mână goală, efecte letale simultane și reluare|End Turn disponibil când e legal, verdict unic conform motorului|
|24|JSON invalid, versiune necunoscută, GUID duplicat|Respingere fără suprascriere|
|25|Vinde ultima armă echipată în două hărți|Eliberare atomică, fără bonus rezidual|
|26|Modifică definiția unui adversar între salvare și reluare|Instanța activă păstrează valorile inițiale|

Criteriu de lansare: toate scenariile valide, zero orfani, zero recompense duplicate, paritate DTO și restaurare demonstrată din backup. Controlează planul interogării Load Game și dimensiunea snapshoturilor după 100 de ture. Evenimentele vechi nu se duplică în snapshot.
