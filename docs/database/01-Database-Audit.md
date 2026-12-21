# Audit ASHTONIA · The Crown of Ash

[Începe cu ERD](03-Database-ERD.md) · [Decizii](02-Database-Architecture.md) · [Dicționar](04-Data-Dictionary.md) · [Schema](05-Database-Schema.sql) · [Indexuri](06-Indexes-And-Constraints.sql) · [Seed](07-Seed-Data-Plan.md) · [EF](08-EF-Core-Mapping-Plan.md) · [Migrare](09-Migration-Plan.md) · [Salvare](10-Battle-Persistence.md) · [Tranzacții](11-Transactions-And-Concurrency.md) · [Teste](12-Database-Test-Plan.md) · [DBML](13-Ashtonia.dbml)

Analiza folosește fișierele locale inclusiv modificările necomise. Modelul propus acoperă fluxul Arena. Nicio modificare a codului sau a datelor.

|Sursă în src/|Stare observată|Consecință pentru SQL|
|---|---|---|
|DnDGame.API/Services/AuthenticatedPlayerService.cs și DnDGame.BusinessLayer/Services/CharacterService.cs|OwnerId este contul ca text. Account.CharacterId poate fi null. PlayerId nu are aceeași semnificație în toate DTO-urile.|Characters.AccountId unic. Rezolvă CharacterId prin contul autentificat. Test cu ID-uri diferite.|
|DnDGame.MockData/InMemoryGameDataStore.cs și Repositories|Liste, contoare locale, navigări populate la citire.|Identități SQL pentru rânduri noi, ID-uri stabile de catalog. Reconstituie agregatele în repository.|
|DnDGame.MockData/JsonPlayerProfileStore.cs și DnDGame.API/ProfileSaveFilter.cs|Scriere globală după acțiuni, cu semafor în proces. Exportă Accounts, Characters, Skills, Inventory, Sessions, Battles active v2, Decks Arena class și BattleDecks.|Lipsesc istoricul complet, achizițiile, colecția integrală, talentele și realizările. Nu fabrica date lipsă. Persistă numai agregatele afectate.|
|DnDGame.MockData/ArenaService.cs|Caută sesiunea după erou și hartă, permite ReplaceBattleId, echipamentul aparține luptei. Pachetul se caută după nume.|Cheie unică de sesiune, index activ filtrat, comenzi idempotente. Păstrează echiparea pe duel.|
|DnDGame.BusinessLayer/Services/BattleService.cs și Engines/DeckEngine.cs|Pachetul de luptă are copii GUID. Recompensa înlocuiește o carte cu aceeași definiție și daune mărite.|Separă CardId, CopyId și InstanceId. Păstrează valorile efective ale cărților din duelurile deja pornite.|
|DnDGame.Domain/Engine/Battle/ArenaRules.cs, Cards/CardEngine.cs, Turn/TurnEngine.cs, Effects/EffectEngine.cs|Inițiativă, modificatori, efecte și verificări 2D6 în motor.|Conservă starea și ordinea. Calculele rămân în Domain.|
|Services/ExperienceService.cs și CombatExperienceCalculator.cs din BusinessLayer|XP cumulativ. Recompensa este deduplicată și prin ExperienceRewardedBattleIds.|Praguri cumulative. PK de recompensă și registru separat de victorii importate.|
|SkillService, ShopService, MockCharacterInventoryRepository|Deblocări și cantități pe CharacterId. Vânzarea ultimei unități poate afecta mai multe lupte.|Tranzacție pe erou, stoc și echipări active.|
|TheCrownofAsh/src/api/battleApi.ts, characterApi.ts, shopApi.ts, pages/Map/Map.tsx și features/skill-tree|Frontendul cere lista de salvări, starea, acțiunile permise și logul. Codurile identifică iconurile și abilitățile.|Păstrează JSON camelCase, GUID-urile, valorile enum și codurile. availableActions, canEndTurn, costul calculat și imaginile se reconstruiesc.|

## Inventar și limite

Cheile, proprietățile și relațiile țintă sunt în 04. RaceAttributeRange devine Ranges. CharacterSkillUnlock devine Unlocks. Location și LocationDefinition se reconciliază după ID. LocationEncounterDefinition furnizează doar referințe compatibile cu rotația Arena. CardCollection se proiectează din Access și OwnedCards. BattleDeck, CardInstance, ActiveEffect, DiceCheck și BattleState se serializează prin contractul 10. BattleLogEntry devine Events. SessionLogEntry narativ rămâne separat. AchievementProgress și AchievementEvent devin Progress și AchievementEvents.

CollectionEntry este un catalog descriptiv diferit de copiile jucătorului. Păstrează seedul actual pentru colecția enciclopedică și metadatele editoriale Card (lore, texte pasive, tipuri auxiliare). RaceTraits și ClassFeatures au tabele. Quest, Adventure, StoryNode, StoryScene, Choice, PlayerQuest, ScenarioProgress și LocationProgress narativ nu se transferă în Arena. Nu elimina sursa lor la schimbarea providerului. Setările audio locale și sesiunile cookie nu au nevoie de tabele noi în această etapă.
