# Proiectarea bazei de date — Crown of Ash

Propunere pentru Microsoft SQL Server și EF Core, bazată pe entitățile existente. Acest document nu este o migrare și nu schimbă comportamentul aplicației. Deciziile despre reluarea campaniei și progresul permanent trebuie confirmate înainte de implementare.

## 1. Modelul principal

Un cont poate exista fără personaj. Pentru comportamentul actual, un cont are maximum un personaj. Personajul poate avea mai multe sesiuni de campanie, dar maximum una activă. Cărțile și deckurile aparțin personajului; scenariul, questurile, locațiile și luptele aparțin sesiunii.

```mermaid
erDiagram
    ACCOUNTS ||--o| CHARACTERS : owns
    RACES ||--o{ CHARACTERS : defines
    CLASSES ||--o{ CHARACTERS : defines
    CHARACTERS ||--o{ GAME_SESSIONS : plays
    ADVENTURES ||--o{ GAME_SESSIONS : runs
    CHARACTERS ||--o{ CHARACTER_CARDS : owns
    CARDS ||--o{ CHARACTER_CARDS : defines
    CHARACTERS ||--o{ DECKS : builds
    DECKS ||--o{ DECK_CARDS : contains
    CARDS ||--o{ DECK_CARDS : defines
    GAME_SESSIONS ||--o| SCENARIO_PROGRESS : saves
    GAME_SESSIONS ||--o{ SESSION_QUESTS : tracks
    QUESTS ||--o{ SESSION_QUESTS : defines
    GAME_SESSIONS ||--o{ SESSION_LOCATIONS : unlocks
    LOCATIONS ||--o{ SESSION_LOCATIONS : defines
    GAME_SESSIONS ||--o{ BATTLES : contains
    ENEMIES ||--o{ BATTLES : defines
    BATTLES ||--o{ BATTLE_CARDS : contains
    BATTLES ||--o{ BATTLE_EFFECTS : contains
    BATTLES ||--o{ BATTLE_LOGS : records
```

PK = cheie primară; FK = cheie externă; UQ = unicitate. Identificatorii numerici rămân `int`, pentru compatibilitate cu C#. Instanțele de cărți și invocatori folosesc `uniqueidentifier`. Datele calendaristice sunt `datetime2(7)` în UTC, valorile monetare viitoare sunt întregi, iar parolele rămân hashuri produse de PasswordHasher.

### Tipuri și convenții pentru SQL Server

Schema folosește tipuri compatibile cu SQL Server 2016 și versiunile ulterioare; nu presupune tipul JSON nativ din versiunile mai noi.

| Date | Tip SQL Server | Observații |
|---|---|---|
| ID numeric generat | int IDENTITY(1,1) | PK; pentru cataloage se pot folosi ID-uri explicite fără IDENTITY |
| Referință numerică | int | FK de același tip ca PK |
| Instanță de carte/invocator | uniqueidentifier | corespunde Guid din C# |
| Nume, coduri, chei | nvarchar(n) | lungime explicită, de exemplu 100 pentru nume și 256 pentru email; cheile indexate nu folosesc MAX |
| Descriere, dialog, hash de parolă | nvarchar(max) | text Unicode; hashul nu se indexează |
| Configurație JSON | nvarchar(max) | CHECK (ISJSON(configuration) = 1); pentru NULL permis: CHECK (configuration IS NULL OR ISJSON(configuration) = 1) |
| Boolean | bit | 0/1, de regulă NOT NULL |
| Nivel, XP, cantitate, status | int | enumuri cu valori stabile și CHECK pentru domeniul valid |
| Moment calendaristic | datetime2(7) | UTC; pentru data creării se poate folosi DEFAULT SYSUTCDATETIME() |
| Token de concurență version | rowversion | generat de server; byte[] în C#, configurat prin IsRowVersion(); nu este dată calendaristică |

Tabelele se creează în schema `dbo`. Normalizarea emailului și username-ului se aplică înainte de salvare; collation-ul coloanelor se stabilește explicit pentru aceeași politică de unicitate ca în aplicație. Flagurile și codurile care sunt case-sensitive în C# trebuie să aibă o collation compatibilă, nu să preia accidental comparația case-insensitive implicită.

Documentație: [JSON și validarea cu ISJSON](https://learn.microsoft.com/en-us/sql/relational-databases/json/index-json-data), [indexuri filtrate](https://learn.microsoft.com/en-us/sql/t-sql/statements/create-index-transact-sql), [rowversion](https://learn.microsoft.com/en-us/sql/t-sql/data-types/rowversion-transact-sql).

## 2. Conturi și personaje

| Tabel | Coloane principale | Reguli |
|---|---|---|
| accounts | id PK, username, normalized_username, email, normalized_email, password_hash, created_at | UQ normalized_username; UQ normalized_email |
| characters | id PK, account_id FK, name, race_id FK, class_id FK, max_health, current_health, strength, dexterity, intelligence, charisma, level, current_xp, skill_points, created_at, version | UQ account_id; level ≥ 1; XP și skill points ≥ 0; 0 ≤ current_health ≤ max_health |
| character_talents | character_id FK, talent_id FK, unlocked_at | PK(character_id, talent_id) |

Relația se păstrează într-un singur loc: `characters.account_id`. `Account.CharacterId` devine o valoare obținută prin relație, iar `PlayerCharacter.OwnerId` se înlocuiește cu FK numeric. Nu păstrăm simultan două legături independente care se pot contrazice. Contul autentificat se rezolvă din cookie, apoi personajul din relație; API-ul nu tratează account_id și character_id ca fiind același ID.

Portretul se rezolvă prin perechea rasă/clasă, conform modelului actual. Cookie-urile nu necesită un tabel de tokenuri. Persistența cheilor Data Protection este o configurare separată de schema jocului.

## 3. Cataloage și reguli

Aceste tabele conțin definițiile comune tuturor jucătorilor, încărcate inițial din seedere. ID-urile deja folosite de scenarii și questuri trebuie păstrate.

| Tabel | Coloane și relații |
|---|---|
| races | id PK, code UQ, name, description |
| race_attribute_ranges | race_id FK, attribute, min_value, max_value; PK(race_id, attribute), min ≤ max |
| race_traits | id PK, race_id FK, name, description, configuration nvarchar(max) JSON |
| classes | id PK, code UQ, name, description |
| class_features | id PK, class_id FK, name, required_level, configuration nvarchar(max) JSON |
| character_portraits | id PK, race_id FK, class_id FK, image_path; UQ(race_id, class_id) |
| talents | id PK, code UQ, name, description, required_level, class_id FK nullable, configuration nvarchar(max) JSON |
| cards | id PK, code UQ, name, description, type, category, rarity, base_cost, base_damage, target_type, effect_type, required_class_id FK nullable, required_level, configuration nvarchar(max) JSON |
| enemies | id PK, code UQ, name, family, tier, health, defense, attack_bonus, damage_amount, xp_reward, image_path, ability_configuration nvarchar(max) JSON |
| locations | id PK, slug UQ, name, description, recommended_minimum_level, background_image, is_safe |
| location_encounters | id PK, location_id FK, enemy_id FK, encounter_tier, sub_location nullable, repeatable, availability_rules nvarchar(max) JSON |
| race_route_steps | race_id FK, route_order, location_id FK, recommended_level; PK(race_id, route_order) |
| adventures | id PK, code UQ, name, description, content_version |

`Location` și `LocationDefinition` descriu aceeași locație din două perspective: se consolidează într-un singur catalog, cu mapare pentru ambele contracte existente. Ruta permite aceeași locație la mai multe poziții: întoarcerea finală la Hero's Overlook nu este un duplicat invalid.

Nu se impune UQ(enemy.family, enemy.tier): există mai mulți bossi din aceeași familie. Pentru întâlniri, identitatea este `location_encounters.id`, nu doar perechea locație/inamic, deoarece sublocațiile și regulile pot diferi.

## 4. Colecție și deckuri

| Tabel | Coloane principale | Reguli |
|---|---|---|
| character_cards | character_id FK, card_id FK, unlocked, quantity, visibility_rule | PK(character_id, card_id); quantity ≥ 0 |
| decks | id PK, character_id FK, name, description, created_at, updated_at, version | index character_id |
| deck_cards | deck_id FK, card_id FK, quantity | PK(deck_id, card_id); quantity > 0 |

`CardCollection` poate fi reconstruită din `character_cards`; nu are nevoie de un tabel separat fără date proprii. Două copii ale aceleiași cărți într-un deck se reprezintă prin `quantity=2`, nu printr-un many-to-many implicit care elimină duplicatele.

Limitele de 20–40 cărți, maximum de copii și verificarea că jucătorul deține cărțile se aplică în serviciu, în aceeași tranzacție cu salvarea deckului. Acestea sunt reguli între mai multe rânduri și nu se exprimă printr-un simplu CHECK pe `deck_cards`.

## 5. Poveste și questuri

| Tabel | Coloane principale |
|---|---|
| story_scenes | id PK, adventure_id FK, location_id FK, title, act, chapter, background_image, is_final |
| story_dialogues | id PK, scene_id FK, dialogue_order, speaker, dialogue_type, text; UQ(scene_id, dialogue_order) |
| story_choices | id PK, scene_id FK, choice_order, text, next_scene_id FK nullable; UQ(scene_id, choice_order) |
| choice_requirements | id PK, choice_id FK, rule_order, configuration nvarchar(max) JSON |
| choice_consequences | id PK, choice_id FK, consequence_order, configuration nvarchar(max) JSON |
| quests | id PK, adventure_id FK, code UQ, title, description, quest_type, giver, recommended_level, maximum_level nullable, is_optional, required_flags nvarchar(max) JSON, result_flags nvarchar(max) JSON |
| quest_locations | quest_id FK, location_id FK, is_primary; PK(quest_id, location_id) |
| quest_objectives | id PK, quest_id FK, objective_order, description, objective_type, required_amount, is_optional; UQ(quest_id, objective_order) |
| quest_prerequisites | id PK, quest_id FK, required_quest_id FK nullable, required_status nullable, minimum_level nullable, required_flag nullable, required_flag_value nullable |
| quest_rewards | id PK, quest_id FK, reward_order, experience, war_score, configuration nvarchar(max) JSON |
| objective_rewards | id PK, objective_id FK, reward_order, experience, war_score, configuration nvarchar(max) JSON |
| quest_outcomes | id PK, quest_id FK, outcome_order, configuration nvarchar(max) JSON |
| reward_location_unlocks | quest_reward_id FK, location_id FK; PK(quest_reward_id, location_id) |
| objective_reward_location_unlocks | objective_reward_id FK, location_id FK; PK(objective_reward_id, location_id) |
| choice_location_unlocks | consequence_id FK, location_id FK; PK(consequence_id, location_id) |

Referințele structurale rămân FK. `nvarchar(max) JSON` este rezervat configurațiilor variabile ale regulilor, nu înlocuiește relațiile de proprietate. Referințele la questuri, rase, clase și locații din configurațiile JSON care nu au coloane FK trebuie validate de importul seedurilor.

Codul are două grafuri: `StoryNode/Choice` și `StoryScene/StoryChoice`. Nu se șterge primul cât timp BattleService îl folosește. În prima migrare se păstrează și `story_nodes(id, adventure_id, enemy_id nullable, ...)` și `node_choices(id, node_id, next_node_id nullable, configuration nvarchar(max) JSON)`. Ulterior se poate unifica graful, printr-o schimbare separată a serviciilor și migrarea referințelor.

## 6. Progresul unei sesiuni

| Tabel | Coloane principale | Reguli |
|---|---|---|
| game_sessions | id PK, character_id FK, adventure_id FK, current_node_id FK nullable, status, started_at, completed_at nullable, version | maximum o sesiune activă/personaj |
| scenario_progress | session_id PK/FK, current_scene_id FK, is_completed, ash_clock, corruption, war_score | relație 0..1 cu sesiunea; contoare nenegative |
| session_story_flags | session_id FK, flag_key, value | PK(session_id, flag_key) |
| session_companion_loyalty | session_id FK, companion_id FK, value | PK(session_id, companion_id) |
| session_quests | id PK, session_id FK, quest_id FK, status, current_objective_index, started_at nullable, completed_at nullable | UQ(session_id, quest_id) |
| session_objectives | session_quest_id FK, quest_id, objective_id, amount | PK(session_quest_id, objective_id); amount ≥ 0 |
| session_locations | session_id FK, location_id FK, status, unlocked_at_level nullable, visited, completed | PK(session_id, location_id); maximum o locație curentă/sesiune |
| session_location_flags | session_id, location_id, flag_key, value | PK(session_id, location_id, flag_key); FK către session_locations |
| session_choice_history | id PK, session_id FK, scene_id FK, choice_id FK, sequence_number, selected_at | UQ(session_id, sequence_number) |
| session_logs | id PK, session_id FK, sequence_number, type, message, created_at | UQ(session_id, sequence_number) |

`session_objectives` trebuie să verifice prin FK compuse că obiectivul aparține aceluiași quest ca `session_quests`. Similar, istoricul alegerilor trebuie să verifice că alegerea aparține scenei înregistrate.

Un catalog `companions(id, code UQ, name)` este necesar înainte de a pune FK pe loyalty: codul actual are dicționare de ID-uri, fără o entitate completă pentru companioni. Până la definirea catalogului, loyalty poate fi păstrat temporar în `scenario_progress.companion_loyalty nvarchar(max) JSON`, cu această limitare explicită.

Nu păstrăm două surse autoritare pentru locații: `ScenarioProgress.UnlockedLocationIds` se reconstruiește din `session_locations`. `ScenarioProgress.QuestProgress` se reconstruiește din progresul questurilor/obiectivelor după verificarea semanticii fiecărui contor. Contoarele narative independente, dacă există, primesc `session_counters(session_id, counter_key, value)`.

Mutarea progresului locațiilor de la personaj la sesiune este o decizie propusă: o campanie nouă începe cu propriile locații și questuri. Nivelul, XP, cărțile și talentele rămân permanente pe personaj, conform entităților actuale. Dacă „New Game” trebuie să reseteze și acestea, schema trebuie ajustată înainte de implementare.

## 7. Lupte care se pot relua după restart

| Tabel | Coloane principale |
|---|---|
| battles | id PK, session_id FK, enemy_id FK, location_id FK nullable, encounter_id FK nullable, status, current_turn, round, player_health, player_max_health, enemy_health, player_energy, max_energy, player_block, enemy_block, summoner_instance_id uniqueidentifier nullable, rewards_granted, started_at, completed_at nullable, version |
| battle_decks | battle_id PK/FK, source_deck_id FK nullable, total_drawn, total_discarded |
| battle_cards | instance_id uniqueidentifier PK, battle_id FK, card_id FK, zone, position, temporary_cost_modifier, temporary_damage_modifier |
| battle_effects | id PK, battle_id FK, effect_type, target, value, remaining_duration, stack_count |
| battle_logs | id PK, battle_id FK, sequence_number, round, message, event_data nvarchar(max) JSON, created_at; UQ(battle_id, sequence_number) |
| battle_reward_grants | battle_id PK/FK, xp_amount, granted_at |
| summoner_reward_grants | session_id FK, summoner_instance_id uniqueidentifier, battle_id FK, xp_amount, granted_at; PK(session_id, summoner_instance_id) |

`zone` este hand/draw/discard. UQ(battle_id, zone, position) păstrează ordinea și împiedică ocuparea aceleiași poziții de două cărți. SQL Server nu oferă constrângeri UNIQUE amânate până la commit. Reordonarea pilelor folosește două etape în aceeași tranzacție: mutarea tuturor pozițiilor afectate într-un interval temporar neocupat, apoi atribuirea pozițiilor finale. La începutul luptei se copiază compoziția deckului; editarea deckului original nu schimbă lupta existentă.

Invocatorul este o instanță identificată prin UUID, nu un EnemyId. Tabelele de acordare XP înlocuiesc HashSet-urile din GameSession și previn recompensele duplicate. `RewardsGranted` poate rămâne o proiecție/cache actualizată în aceeași tranzacție; registrul recompenselor este autoritar.

Maximum o luptă activă/sesiune. Pentru luptele terminale se păstrează rezultatul și logurile; nu este obligatoriu să se păstreze permanent pilele de cărți, dacă nu se cere replay complet. Dacă seedurile se schimbă, luptele active trebuie să folosească definiții versionate sau snapshoturi ale statisticilor inițiale, astfel încât o actualizare de catalog să nu schimbe o luptă în curs.

## 8. Integritate și tranzacții

- Indexuri pe FK-urile consultate frecvent: character/account, session/character, battle/session, quest/adventure, scene/adventure și scene/location. PK compuse acoperă căutările după primul câmp; se adaugă indexuri pe al doilea doar unde interogările le cer.
- Unicitate pentru username/email normalizate, un personaj/cont, un progres/session și un quest/session. Indexuri unice filtrate pentru sesiunea activă/personaj, lupta activă/session și locația curentă/session.
- Statusurile și enumurile au valori persistente stabile, documentate în mapping. Nu se schimbă ordinea enumurilor C# fără o migrare.
- Conținutul de referință folosit în salvări nu se șterge în cascadă. FK restrictive și arhivarea campaniilor protejează istoricul. Ștergerea controlată a unui cont poate elimina datele lui într-o tranzacție, cu politici explicite pentru istoricul păstrat.
- Finalizarea questului: status + XP + puncte + flaguri + locații se salvează atomic. O cerere repetată nu acordă din nou recompensa.
- Acțiunea de luptă: carte + energie + HP + efecte + log + eventual XP se salvează atomic. `version` permite optimistic concurrency; o versiune depășită produce conflict și reîncărcarea stării.
- Crearea personajului și a datelor inițiale este atomică. UQ(account_id) protejează și împotriva a două cereri simultane.
- `current_node_id` și `current_scene_id` pot fi nule înaintea inițializării; valoarea `0` din mock nu devine FK invalid în baza de date.

În SQL Server, FK-urile care protejează cataloagele folosesc `ON DELETE NO ACTION`. Pentru relațiile multiple dintre sesiuni, lupte și recompense se preferă ștergerea explicită în tranzacție, evitând configurări cu multiple cascade paths. FK-urile nu creează automat indexuri; indexurile necesare se declară în mappinguri/migrări.

Exemplu de index filtrat pentru sesiunea activă, presupunând că mappingul persistent definește `status = 0` drept InProgress:

```sql
CREATE UNIQUE INDEX UX_game_sessions_active_character
ON dbo.game_sessions(character_id)
WHERE status = 0;
```

Valoarea filtrului trebuie verificată față de enumul real înainte de migrare. Același mecanism se aplică luptei active/sesiune și locației curente/sesiune, cu propriile valori de status.

## 9. Extensii ulterioare

Inventarul, magazinul, echipamentul și achievements nu au încă un model backend complet. Se proiectează separat înainte de migrare: `items`, `character_items`, `equipment_slots`, `character_equipment`, `shops`, `shop_offers`, `wallet_transactions`, `achievements`, `character_achievements`. Nu se confundă automat itemurile din colecția vizuală cu `cards` din combat.

Skill tree poate extinde `talents` prin `talent_prerequisites` și costuri; deblocările se salvează în `character_talents`. Structura exactă depinde de regulile aprobate, nu doar de pozițiile nodurilor din interfață.

## 10. Ordinea implementării

1. Confirmarea regulilor de New Game, a duratei progresului și a identității account/character/session.
2. Proiect `DnDGame.DataAccessLayer`, DbContext și mappinguri EF Core cu providerul Microsoft.EntityFrameworkCore.SqlServer și UseSqlServer, fără dependențe noi în Domain.
3. Cataloage și seeduri cu ID-uri stabile; validarea grafului, regulilor și FK-urilor.
4. Conturi/personaje, apoi colecții/deckuri și repository-uri reale.
5. Sesiuni, scenarii, questuri și locații; adaptarea serviciilor la session_id pentru progres.
6. Persistența stării luptei, controlul concurenței și acordarea XP într-o tranzacție.
7. Teste de integrare pe Microsoft SQL Server: restart și reluare, rollback, acces între conturi, două cereri simultane, recompensă acordată o singură dată.
8. Import controlat al profilurilor JSON existente; mockurile rămân pentru teste, iar API-ul folosește repository-urile DB.

Schema este pregătită pentru implementare ca direcție de design, dar nu reprezintă un DDL complet: lungimile textelor, toate configurațiile catalogului și politicile de reset trebuie finalizate împreună cu mappingurile și migrările.
