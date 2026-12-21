# Migrare reversibilă

Fiecare etapă presupune validarea celei anterioare. Numele de fișiere reprezintă propuneri. Comutarea providerului se face pentru întregul set de operații dependente. Nu permite două surse active de scriere.

|Etapă|Fișiere noi → punct de integrare|Tabele și dependențe|Risc și probă de acceptare|Revenire|
|---|---|---|---|---|
|1 Fundație|AshtoniaDbContext, InitialCreate → API/Program|Toate DDL, apoi 06|Compară sys.tables, FK, indexuri și CHECK cu 04|Dezactivează providerul, păstrează baza izolată|
|2 Conturi|AccountRepository → AuthenticatedPlayerService|Accounts|Unicitate normalizată, login cu hash vechi|Revino la repository JSON|
|3 Erou|CharacterRepository → CharacterService|Races, Classes, Ranges, Levels, Characters, Traits, Features, Portraits|ID-uri diferite cont/erou, generare în limite|Restore checkpoint 2|
|4 Lume|WorldRepository → ArenaService|Locations, Enemies, Encounters|Verifică cele 21 poziții|Reîncarcă seed anterior|
|5 Cărți|DeckRepository → DeckEngine|cards.*|20 exemplare, upgrade izolat|Checkpoint 4 și mock|
|6 Talente|SkillRepository → SkillService|Skills, Prerequisites, Unlocks, Talents, CharacterTalents|Ciclu refuzat și puncte debitate o dată|Checkpoint 5|
|7 Economie|InventoryRepository → ShopService|market.*|Simulează dublă vânzare și sold insuficient|Checkpoint 6|
|8 Duel|BattleRepository, BattleSnapshotMapper → BattleService|Sessions, Battles, Equipment, Commands, Events|Repornește între două acțiuni, compară GUID și efecte|Revino la snapshot original|
|9 Progres|RewardWriter → CombatExperienceCalculator|Rewards, ImportedWins, Progress, AchievementEvents, Achievements|Două cereri de victorie produc o acordare|Anulează tranzacția completă|
|10 Reluare|ArenaSaveQuery → ArenaController|Proiecție Sessions/Battles|Două hărți izolate, înlocuire atomică|Reactivează citirea veche|
|11 Import|ProfileImporter → utilitar offline|Catalog înainte de profil|Reconciliere completă, al doilea import fără diferențe|Restaurare backup înainte de import|
|12 Activare|SqlArenaIntegrationTests → CompositionRoot/DependencyInjection|Toate modulele Arena|Contracte valide și suită existentă verde, fără scriere JSON|Oprește scrierile și reconciliază diferențele înainte de revenire|

## Transfer din profilul existent

1. Identifică Arena:ProfilePath sau %LOCALAPPDATA%/TheCrownOfAsh/arena-profiles.json. Oprește temporar scrierile la transferul final. Copiază fișierul, calculează amprenta, inventariază eventualele date numai în memorie. Nu modifica originalul.
2. Staging separat. Verifică unicitatea numelor și emailurilor după aceeași normalizare ca serviciul, concordanța OwnerId numeric ↔ Account.CharacterId, ID-uri și cantități. Izolează neconcordanțele într-un raport fără hashuri. Nu uni conturile automat.
3. Importă catalogul, conturile și eroii cu identitățile vechi prin IDENTITY_INSERT pe un singur tabel simultan. Păstrează valorile generate, XP cumulativ, aur și puncte. Încarcă inventar, unlocks și date auxiliare disponibile.
4. Pentru fiecare deck, expandează copiile după poziție și referință de catalog. Calculează DamageBonus față de magnitudinea originală. Nu aplica '+' tuturor copiilor. Asociază instanțele după ID, modificatori și ordinea stabilă. La ambiguități care schimbă rezultatul oprește importul eroului. Nu crea copii suplimentare pentru fiecare duel activ.
5. Importă Sessions. Pentru ExperienceRewardedBattleIds fără detalii creează ImportedWins, fără noi plăți. La istoricul complet importă Rewards doar dacă există dovezi. Verifică disjuncția seturilor de ID-uri. Contorul Battles trebuie să depășească și maximul istoric. Nu deduce plăți din sold. Duelurile pierdute fără urme în export nu pot fi reconstruite.
6. Transformă fiecare luptă și BattleDeck în snapshot plus Equipment, comandă Import la revizia 0 și log ordonat. Compară HP, energie, blocaj, GUID-uri, ordine, efecte, victorii, sold și totaluri înainte de commit. Rulează pe o clonă de două ori folosind aceeași amprentă și mapare de identități. Nu importa din nou peste date live.
7. După comutare, păstrează copia inițială read-only. O revenire după noi jocuri cere exportul și reconcilierea modificărilor SQL. Simpla restaurare a JSON-ului vechi ar pierde progres.
