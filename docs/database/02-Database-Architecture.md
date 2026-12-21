# AshtoniaDB · decizii

SQL Server 2019+ cu compatibilitate minimum 150. Șase scheme, 40 de tabele, 55 de FK. În [ERD](03-Database-ERD.md) prima vedere filtrează relațiile secundare. Diagramele următoare grupează relațiile după schema copilului. Un cerc reprezintă opționalitate, bara o unitate, ramificația o mulțime. Tabelele asociative rezolvă N:M. FK compuse folosesc aceeași ordine ca UK din părinte.

- **auth** păstrează identitatea. Un cont are 0 sau 1 personaje. Pentru mai multe personaje se elimină UQ_Characters0 și se introduce alegerea explicită a eroului după autentificare.
- **hero** cuprinde personajul, skill tree și progresul. Cele cinci atribute sunt stabile. MaxHealth este valoarea persistentă de bază. Ranges deservește numai generarea. Nu aduna de două ori bonusul rasei. CharacterTalents și Unlocks sunt sisteme distincte.
- **world** conține definiții și rotații. Progresul provine din Sessions, Rewards și ImportedWins. Șablonul Enemy rămâne independent de HP curent.
- **cards** păstrează o copie per exemplar. Aceeași copie poate participa în mai multe pachete, o singură dată în fiecare. Copia activă din luptă este izolată. Codurile de efect sunt din lista motorului. Orice cod necunoscut blochează publicarea seedului.
- **market** conține catalog, prețuri, inventar și bonuri. Pentru obiecte unice Quantity trebuie să coincidă cu numărul instanțelor disponibile. În MVP articolele existente sunt stive, Instances e opțional. Pentru aur, bonurile și recompensele acoperă fluxurile prezente. Soldul importat este sold inițial. Adaugă registru monetar când apar alte surse sau transferuri.
- **combat** păstrează dueluri, echipare, jurnal și acordări. Saves este o proiecție a duelurilor active. Nu este necesar un tabel suplimentar. Nivelurile, sloturile și categoriile finite folosesc seed sau CHECK. Abilitățile complexe ale adversarilor rămân în motor până când apar reguli independente.

Model operațional în 3NF cu redundanțe deliberate. CharacterId repetat pe legături permite FK compuse contra accesului între eroi. Snapshot este un document de execuție. Soldul și XP sunt materializate pentru citire rapidă. Restul valorilor derivate se calculează în servicii.

## Utilizare ulterioară

În SSMS se va selecta o bază **nouă și goală** AshtoniaDB și se vor evalua 05 apoi 06, fiecare ca batch separat, o singură dată. Nu publica 05 fără 06. DDL de referință pentru review. La integrare se alege o singură cale de creare, preferabil migrarea EF echivalentă. Nu combina scripturile cu InitialCreate pe aceeași bază. Permisiunile de DDL aparțin contului de migrare. Aplicația primește doar operațiile necesare. DBML descrie structura, SQL rămâne autoritatea pentru filtre, CHECK și valori implicite.
