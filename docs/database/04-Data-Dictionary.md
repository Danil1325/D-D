# Dicționar de date

Toate datele temporale sunt UTC. ID-urile de catalog vin din seed. Coloanele IDENTITY se alocă în SQL. PK compuse și UK sunt în ordinea indicată. — cere o valoare explicită dacă nu este nullable.

## auth.Accounts

Cont cu autentificare prin cookie. PK (AccountId). UK (NormalizedUsername). UK (NormalizedEmail).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|AccountId|int|Da||Nu|IDENTITY|Identificator Accounts|
|Username|nvarchar(120)|||Nu|—|Username · Accounts|
|NormalizedUsername|nvarchar(120)|||Nu|—|Normalized Username · Accounts|
|Email|nvarchar(320)|||Nu|—|Email · Accounts|
|NormalizedEmail|nvarchar(320)|||Nu|—|Normalized Email · Accounts|
|PasswordHash|nvarchar(2000)|||Nu|—|Hash existent, fără parola originală|
|CreatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Created At · Accounts|
|UpdatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Updated At · Accounts|
|LastLoginAt|datetime2(3)|||Da|—|Last Login At · Accounts|
|IsActive|bit|||Nu|1|Is Active · Accounts|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

## hero.Races

Rase din catalog. PK (RaceId). UK (Name).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|RaceId|int|Da||Nu|—|Identificator Races|
|Name|nvarchar(120)|||Nu|—|Name · Races|
|Description|nvarchar(2000)|||Nu|—|Description · Races|

## hero.Classes

Clase de referință. PK (ClassId). UK (Name).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|ClassId|int|Da||Nu|—|Identificator Classes|
|Name|nvarchar(120)|||Nu|—|Name · Classes|
|PrimaryAttribute|varchar(48)|||Nu|—|Primary Attribute · Classes|
|Description|nvarchar(2000)|||Nu|—|Description · Classes|

## hero.Ranges

Limite inclusive la generare. PK (RaceId,AttributeCode). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|RaceId|int|Da|Races|Nu|—|Referință în hero.Races|
|AttributeCode|varchar(48)|Da||Nu|—|Identificator Ranges|
|MinValue|int|||Nu|—|Min Value · Ranges|
|MaxValue|int|||Nu|—|Max Value · Ranges|

- (RaceId) → hero.Races (RaceId). Validează RaceId pentru limite inclusive la generare. DELETE/UPDATE NO ACTION.

## hero.Portraits

Imaginea perechii rasă și clasă. PK (RaceId,ClassId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|RaceId|int|Da|Races|Nu|—|Referință în hero.Races|
|ClassId|int|Da|Classes|Nu|—|Referință în hero.Classes|
|AssetKey|nvarchar(2000)|||Nu|—|Asset Key · Portraits|

- (RaceId) → hero.Races (RaceId). Validează RaceId pentru imaginea perechii rasă și clasă. DELETE/UPDATE NO ACTION.

- (ClassId) → hero.Classes (ClassId). Validează ClassId pentru imaginea perechii rasă și clasă. DELETE/UPDATE NO ACTION.

## hero.Traits

Trăsătură rasială descriptivă. PK (TraitId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|TraitId|int|Da||Nu|—|Identificator Traits|
|RaceId|int||Races|Nu|—|Referință în hero.Races|
|Name|nvarchar(120)|||Nu|—|Name · Traits|
|Description|nvarchar(2000)|||Nu|—|Description · Traits|
|IconKey|nvarchar(2000)|||Nu|—|Icon Key · Traits|

- (RaceId) → hero.Races (RaceId). Validează RaceId pentru trăsătură rasială descriptivă. DELETE/UPDATE NO ACTION.

## hero.Features

Trăsătură de clasă. PK (FeatureId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|FeatureId|int|Da||Nu|—|Identificator Features|
|ClassId|int||Classes|Nu|—|Referință în hero.Classes|
|Name|nvarchar(120)|||Nu|—|Name · Features|
|Description|nvarchar(2000)|||Nu|—|Description · Features|
|LevelAcquired|int|||Nu|—|Level Acquired · Features|

- (ClassId) → hero.Classes (ClassId). Validează ClassId pentru trăsătură de clasă. DELETE/UPDATE NO ACTION.

## hero.Levels

Prag cumulativ pentru intrarea în nivel. PK (Level). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|Level|int|Da||Nu|—|Identificator Levels|
|XpThreshold|int|||Nu|—|Xp Threshold · Levels|
|PointsGained|int|||Nu|—|Points Gained · Levels|

## hero.Characters

Erou persistent, fără efectele temporare. PK (CharacterId). UK (AccountId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da||Nu|IDENTITY|Identificator Characters|
|AccountId|int||Accounts|Nu|—|Referință în auth.Accounts|
|Name|nvarchar(120)|||Nu|—|Name · Characters|
|RaceId|int||Races|Nu|—|Referință în hero.Races|
|ClassId|int||Classes|Nu|—|Referință în hero.Classes|
|MaxHealth|int|||Nu|—|Max Health · Characters|
|CurrentHealth|int|||Nu|—|Current Health · Characters|
|Strength|int|||Nu|—|Strength · Characters|
|Dexterity|int|||Nu|—|Dexterity · Characters|
|Intelligence|int|||Nu|—|Intelligence · Characters|
|Charisma|int|||Nu|—|Charisma · Characters|
|Level|int||Levels|Nu|—|Referință în hero.Levels|
|CurrentXp|int|||Nu|—|XP cumulativ, inclusiv nivelurile anterioare|
|SkillPoints|int|||Nu|—|Skill Points · Characters|
|Gold|int|||Nu|—|Monede întregi|
|CreatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Created At · Characters|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

- (AccountId) → auth.Accounts (AccountId). Validează AccountId pentru erou persistent, fără efectele temporare. DELETE/UPDATE NO ACTION.

- (RaceId) → hero.Races (RaceId). Validează RaceId pentru erou persistent, fără efectele temporare. DELETE/UPDATE NO ACTION.

- (ClassId) → hero.Classes (ClassId). Validează ClassId pentru erou persistent, fără efectele temporare. DELETE/UPDATE NO ACTION.

- (Level) → hero.Levels (Level). Validează Level pentru erou persistent, fără efectele temporare. DELETE/UPDATE NO ACTION.

## hero.Talents

Bonus permanent din sistemul de talente existent. PK (TalentId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|TalentId|int|Da||Nu|—|Identificator Talents|
|Name|nvarchar(120)|||Nu|—|Name · Talents|
|Description|nvarchar(2000)|||Nu|—|Description · Talents|
|MinLevel|int|||Nu|—|Min Level · Talents|
|AttributeCode|varchar(48)|||Da|—|Attribute Code · Talents|
|BonusValue|int|||Nu|—|Bonus Value · Talents|

## hero.CharacterTalents

Talente dobândite. PK (CharacterId,TalentId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|TalentId|int|Da|Talents|Nu|—|Referință în hero.Talents|
|AcquiredAtLevel|int|||Nu|—|Acquired At Level · CharacterTalents|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru talente dobândite. DELETE/UPDATE NO ACTION.

- (TalentId) → hero.Talents (TalentId). Validează TalentId pentru talente dobândite. DELETE/UPDATE NO ACTION.

## hero.Skills

Nod de arbore specific rasei și clasei. PK (SkillId). UK (Code).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|SkillId|int|Da||Nu|—|Identificator Skills|
|Code|varchar(180)|||Nu|—|Code · Skills|
|RaceId|int||Races|Nu|—|Referință în hero.Races|
|ClassId|int||Classes|Nu|—|Referință în hero.Classes|
|Name|nvarchar(120)|||Nu|—|Name · Skills|
|Description|nvarchar(2000)|||Nu|—|Description · Skills|
|IconKey|nvarchar(2000)|||Nu|—|Icon Key · Skills|
|Category|int|||Nu|—|Category · Skills|
|Cost|int|||Nu|—|Cost · Skills|
|RequiredLevel|int|||Nu|—|Required Level · Skills|
|MaxRank|int|||Nu|—|Max Rank · Skills|

- (RaceId) → hero.Races (RaceId). Validează RaceId pentru nod de arbore specific rasei și clasei. DELETE/UPDATE NO ACTION.

- (ClassId) → hero.Classes (ClassId). Validează ClassId pentru nod de arbore specific rasei și clasei. DELETE/UPDATE NO ACTION.

## hero.Prerequisites

Toate cerințele sunt obligatorii. PK (SkillId,RequiredSkillId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|SkillId|int|Da|Skills|Nu|—|Referință în hero.Skills|
|RequiredSkillId|int|Da|Skills|Nu|—|Referință în hero.Skills|

- (SkillId) → hero.Skills (SkillId). Validează SkillId pentru toate cerințele sunt obligatorii. DELETE/UPDATE NO ACTION.

- (RequiredSkillId) → hero.Skills (SkillId). Validează RequiredSkillId pentru toate cerințele sunt obligatorii. DELETE/UPDATE NO ACTION.

## hero.Unlocks

Rangul deblocat pe erou. PK (CharacterId,SkillId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|SkillId|int|Da|Skills|Nu|—|Referință în hero.Skills|
|CurrentRank|int|||Nu|—|Current Rank · Unlocks|
|UnlockedAt|datetime2(3)|||Nu|—|Unlocked At · Unlocks|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru rangul deblocat pe erou. DELETE/UPDATE NO ACTION.

- (SkillId) → hero.Skills (SkillId). Validează SkillId pentru rangul deblocat pe erou. DELETE/UPDATE NO ACTION.

## hero.Achievements

Obiective de progres. PK (AchievementId). UK (Code).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|AchievementId|int|Da||Nu|—|Identificator Achievements|
|Code|varchar(180)|||Nu|—|Code · Achievements|
|Title|nvarchar(120)|||Nu|—|Title · Achievements|
|Description|nvarchar(2000)|||Nu|—|Description · Achievements|
|EventType|int|||Nu|—|Event Type · Achievements|
|TargetAmount|int|||Nu|—|Target Amount · Achievements|

## hero.Progress

Progres pe obiectiv. PK (CharacterId,AchievementId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|AchievementId|int|Da|Achievements|Nu|—|Referință în hero.Achievements|
|CurrentAmount|int|||Nu|—|Current Amount · Progress|
|CompletedAt|datetime2(3)|||Da|—|Completed At · Progress|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru progres pe obiectiv. DELETE/UPDATE NO ACTION.

- (AchievementId) → hero.Achievements (AchievementId). Validează AchievementId pentru progres pe obiectiv. DELETE/UPDATE NO ACTION.

## hero.AchievementEvents

Deduplicarea evenimentelor de progres. PK (CharacterId,EventType,EventKey). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|EventType|int|Da||Nu|—|Identificator AchievementEvents|
|EventKey|varchar(180)|Da||Nu|—|Identificator AchievementEvents|
|RecordedAt|datetime2(3)|||Nu|—|Recorded At · AchievementEvents|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru deduplicarea evenimentelor de progres. DELETE/UPDATE NO ACTION.

## world.Locations

Zone de pe hartă. PK (LocationId). UK (Name).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|LocationId|int|Da||Nu|—|Identificator Locations|
|Name|nvarchar(120)|||Nu|—|Name · Locations|
|BackgroundKey|nvarchar(2000)|||Nu|—|Background Key · Locations|
|MinLevel|int|||Nu|—|Min Level · Locations|
|MaxLevel|int|||Nu|—|Max Level · Locations|
|IsSafe|bit|||Nu|0|Is Safe · Locations|

## world.Enemies

Șablon inamic înainte de scalare. PK (EnemyId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|EnemyId|int|Da||Nu|—|Identificator Enemies|
|Name|nvarchar(120)|||Nu|—|Name · Enemies|
|Family|int|||Nu|—|Family · Enemies|
|Tier|int|||Nu|—|Tier · Enemies|
|Health|int|||Nu|—|Health · Enemies|
|Defense|int|||Nu|—|Defense · Enemies|
|AttackBonus|int|||Nu|—|Attack Bonus · Enemies|
|DamageAmount|int|||Nu|—|Damage Amount · Enemies|
|XpReward|int|||Nu|—|Xp Reward · Enemies|
|AbilityText|nvarchar(2000)|||Nu|—|Ability Text · Enemies|
|ImageKey|nvarchar(2000)|||Nu|—|Image Key · Enemies|

## world.Encounters

Rotație de adversari pe zonă. PK (LocationId,Position). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|LocationId|int|Da|Locations|Nu|—|Referință în world.Locations|
|Position|int|Da||Nu|—|Ordine de la zero|
|EnemyId|int||Enemies|Nu|—|Referință în world.Enemies|
|Weight|int|||Nu|—|Weight · Encounters|
|Difficulty|int|||Nu|—|Difficulty · Encounters|

- (LocationId) → world.Locations (LocationId). Validează LocationId pentru rotație de adversari pe zonă. DELETE/UPDATE NO ACTION.

- (EnemyId) → world.Enemies (EnemyId). Validează EnemyId pentru rotație de adversari pe zonă. DELETE/UPDATE NO ACTION.

## cards.Cards

Definiție globală imuabilă pentru jucător. PK (CardId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CardId|int|Da||Nu|—|Identificator Cards|
|Name|nvarchar(120)|||Nu|—|Name · Cards|
|Description|nvarchar(2000)|||Nu|—|Description · Cards|
|CardType|int|||Nu|—|Card Type · Cards|
|Category|int|||Nu|—|Category · Cards|
|Rarity|int|||Nu|—|Rarity · Cards|
|BaseCost|int|||Nu|—|Base Cost · Cards|
|RequiredLevel|int|||Nu|—|Required Level · Cards|
|RequiredClassId|int||Classes|Da|—|Referință în hero.Classes|
|AssetKey|nvarchar(2000)|||Da|—|Asset Key · Cards|
|IsActive|bit|||Nu|1|Is Active · Cards|

- (RequiredClassId) → hero.Classes (ClassId). Validează RequiredClassId pentru definiție globală imuabilă pentru jucător. DELETE/UPDATE NO ACTION.

## cards.Effects

Efect de carte în ordinea rezoluției. PK (CardId,Position). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CardId|int|Da|Cards|Nu|—|Referință în cards.Cards|
|Position|int|Da||Nu|—|Ordine de la zero|
|EffectCode|varchar(48)|||Nu|—|Effect Code · Effects|
|TargetCode|varchar(48)|||Nu|—|Target Code · Effects|
|Magnitude|int|||Nu|—|Magnitude · Effects|
|Duration|int|||Nu|—|Duration · Effects|
|ScalingAttribute|varchar(48)|||Da|—|Scaling Attribute · Effects|
|ConditionCode|varchar(48)|||Da|—|Condition Code · Effects|

- (CardId) → cards.Cards (CardId). Validează CardId pentru efect de carte în ordinea rezoluției. DELETE/UPDATE NO ACTION.

## cards.Starters

Compoziția inițială, total 20. PK (ClassId,CardId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|ClassId|int|Da|Classes|Nu|—|Referință în hero.Classes|
|CardId|int|Da|Cards|Nu|—|Referință în cards.Cards|
|Quantity|int|||Nu|—|Quantity · Starters|

- (ClassId) → hero.Classes (ClassId). Validează ClassId pentru compoziția inițială, total 20. DELETE/UPDATE NO ACTION.

- (CardId) → cards.Cards (CardId). Validează CardId pentru compoziția inițială, total 20. DELETE/UPDATE NO ACTION.

## cards.Access

Deblocare independentă de cantitatea deținută. PK (CharacterId,CardId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|CardId|int|Da|Cards|Nu|—|Referință în cards.Cards|
|VisibilityRule|int|||Nu|—|Visibility Rule · Access|
|UnlockedAt|datetime2(3)|||Da|—|Unlocked At · Access|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru deblocare independentă de cantitatea deținută. DELETE/UPDATE NO ACTION.

- (CardId) → cards.Cards (CardId). Validează CardId pentru deblocare independentă de cantitatea deținută. DELETE/UPDATE NO ACTION.

## cards.OwnedCards

O copie fizică deținută și îmbunătățită individual. PK (CopyId). UK (CharacterId,CopyId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CopyId|int|Da||Nu|IDENTITY|Identificator OwnedCards|
|CharacterId|int||Characters|Nu|—|Referință în hero.Characters|
|CardId|int||Cards|Nu|—|Referință în cards.Cards|
|UpgradeLevel|int|||Nu|0|Upgrade Level · OwnedCards|
|DamageBonus|int|||Nu|—|Bonus permanent al copiei|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru o copie fizică deținută și îmbunătățită individual. DELETE/UPDATE NO ACTION.

- (CardId) → cards.Cards (CardId). Validează CardId pentru o copie fizică deținută și îmbunătățită individual. DELETE/UPDATE NO ACTION.

## cards.Decks

Pachet reutilizabil al eroului. PK (DeckId). UK (CharacterId,Name). UK (CharacterId,DeckId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|DeckId|int|Da||Nu|IDENTITY|Identificator Decks|
|CharacterId|int||Characters|Nu|—|Referință în hero.Characters|
|Name|nvarchar(120)|||Nu|—|Name · Decks|
|Description|nvarchar(2000)|||Nu|—|Description · Decks|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru pachet reutilizabil al eroului. DELETE/UPDATE NO ACTION.

## cards.DeckCards

Poziția copiei în pachet înainte de amestecare. PK (DeckId,Position). UK (DeckId,CopyId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int||Characters, Decks, OwnedCards|Nu|—|Referință în hero.Characters, cards.Decks, cards.OwnedCards|
|DeckId|int|Da|Decks|Nu|—|Referință în cards.Decks|
|Position|int|Da||Nu|—|Ordine de la zero|
|CopyId|int||OwnedCards|Nu|—|Referință în cards.OwnedCards|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru poziția copiei în pachet înainte de amestecare. DELETE/UPDATE NO ACTION.

- (CharacterId,DeckId) → cards.Decks (CharacterId,DeckId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

- (CharacterId,CopyId) → cards.OwnedCards (CharacterId,CopyId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## market.Items

Catalog comun magazin și inventar. PK (ItemId). UK (Code).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|ItemId|int|Da||Nu|—|Identificator Items|
|Code|varchar(180)|||Nu|—|Code · Items|
|Name|nvarchar(120)|||Nu|—|Name · Items|
|Category|int|||Nu|—|Category · Items|
|AssetKey|nvarchar(2000)|||Nu|—|Asset Key · Items|
|BuyPrice|int|||Nu|—|Buy Price · Items|
|SellPrice|int|||Nu|—|Sell Price · Items|
|Stackable|bit|||Nu|—|Permite cumularea unităților|
|IsActive|bit|||Nu|1|Is Active · Items|

## market.ItemEffects

Bonus la echipare sau consum. PK (ItemId,Position). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|ItemId|int|Da|Items|Nu|—|Referință în market.Items|
|Position|int|Da||Nu|—|Ordine de la zero|
|EffectCode|varchar(48)|||Nu|—|Effect Code · ItemEffects|
|Magnitude|int|||Nu|—|Magnitude · ItemEffects|

- (ItemId) → market.Items (ItemId). Validează ItemId pentru bonus la echipare sau consum. DELETE/UPDATE NO ACTION.

## market.Inventory

Stoc al personajului per articol. PK (CharacterId,ItemId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int|Da|Characters|Nu|—|Referință în hero.Characters|
|ItemId|int|Da|Items|Nu|—|Referință în market.Items|
|Quantity|int|||Nu|—|Quantity · Inventory|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru stoc al personajului per articol. DELETE/UPDATE NO ACTION.

- (ItemId) → market.Items (ItemId). Validează ItemId pentru stoc al personajului per articol. DELETE/UPDATE NO ACTION.

## market.Instances

Identitate opțională pentru exemplare unice. PK (InstanceId). UK (CharacterId,ItemId,InstanceId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|InstanceId|uniqueidentifier|Da||Nu|—|Identificator Instances|
|CharacterId|int||Inventory|Nu|—|Referință în market.Inventory|
|ItemId|int||Inventory|Nu|—|Referință în market.Inventory|

- (CharacterId,ItemId) → market.Inventory (CharacterId,ItemId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## market.Transactions

Bon validat al unei cumpărări sau vânzări. PK (TransactionId). UK (CharacterId,RequestId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|TransactionId|int|Da||Nu|IDENTITY|Identificator Transactions|
|CharacterId|int||Characters|Nu|—|Referință în hero.Characters|
|RequestId|uniqueidentifier|||Nu|—|Identificator stabil la retry|
|Kind|varchar(48)|||Nu|—|Kind · Transactions|
|BalanceBefore|int|||Nu|—|Balance Before · Transactions|
|BalanceAfter|int|||Nu|—|Balance After · Transactions|
|CreatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Created At · Transactions|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru bon validat al unei cumpărări sau vânzări. DELETE/UPDATE NO ACTION.

## market.Lines

Preț fixat la tranzacție. PK (TransactionId,ItemId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|TransactionId|int|Da|Transactions|Nu|—|Referință în market.Transactions|
|ItemId|int|Da|Items|Nu|—|Referință în market.Items|
|Quantity|int|||Nu|—|Quantity · Lines|
|UnitPrice|int|||Nu|—|Unit Price · Lines|

- (TransactionId) → market.Transactions (TransactionId). Validează TransactionId pentru preț fixat la tranzacție. DELETE/UPDATE NO ACTION.

- (ItemId) → market.Items (ItemId). Validează ItemId pentru preț fixat la tranzacție. DELETE/UPDATE NO ACTION.

## combat.Sessions

Un progres per erou și locație, inclusiv arena implicită. PK (SessionId). UK (CharacterId,LocationId). UK (CharacterId,SessionId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|SessionId|int|Da||Nu|IDENTITY|Identificator Sessions|
|CharacterId|int||Characters|Nu|—|Referință în hero.Characters|
|LocationId|int||Locations|Da|—|Referință în world.Locations|
|StartedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Started At · Sessions|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru un progres per erou și locație, inclusiv arena implicită. DELETE/UPDATE NO ACTION.

- (LocationId) → world.Locations (LocationId). Validează LocationId pentru un progres per erou și locație, inclusiv arena implicită. DELETE/UPDATE NO ACTION.

## combat.Battles

Duel cu stare curentă și versiune optimistă. PK (BattleId). UK (CharacterId,BattleId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|BattleId|int|Da||Nu|IDENTITY|Identificator Battles|
|CharacterId|int||Characters, Sessions, Decks|Nu|—|Referință în hero.Characters, combat.Sessions, cards.Decks|
|SessionId|int||Sessions|Nu|—|Referință în combat.Sessions|
|DeckId|int||Decks|Nu|—|Referință în cards.Decks|
|EnemyId|int||Enemies|Nu|—|Referință în world.Enemies|
|Status|int|||Nu|—|0 activ, 1 victorie, 2 înfrângere, 3 abandon|
|Wave|int|||Nu|—|Victorii anterioare la start|
|RulesVersion|int|||Nu|—|Versiunea motorului|
|SnapshotVersion|int|||Nu|—|Formatul documentului JSON|
|Revision|int|||Nu|0|Numărul comenzii acceptate|
|Snapshot|nvarchar(max)|||Nu|—|Stare completă de reluare, vezi 10|
|StartedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Started At · Battles|
|CompletedAt|datetime2(3)|||Da|—|Completed At · Battles|
|Version|rowversion|||Nu|SQL|Token de concurență, nu dată|

- (CharacterId) → hero.Characters (CharacterId). Validează CharacterId pentru duel cu stare curentă și versiune optimistă. DELETE/UPDATE NO ACTION.

- (EnemyId) → world.Enemies (EnemyId). Validează EnemyId pentru duel cu stare curentă și versiune optimistă. DELETE/UPDATE NO ACTION.

- (CharacterId,SessionId) → combat.Sessions (CharacterId,SessionId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

- (CharacterId,DeckId) → cards.Decks (CharacterId,DeckId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## combat.Equipment

Echipament activ doar în duel. PK (BattleId,Slot). UK (BattleId,ItemId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|CharacterId|int||Battles, Inventory, Instances|Nu|—|Referință în combat.Battles, market.Inventory, market.Instances|
|BattleId|int|Da|Battles|Nu|—|Referință în combat.Battles|
|Slot|varchar(48)|Da||Nu|—|Poziție în echipament|
|ItemId|int||Inventory, Instances|Nu|—|Referință în market.Inventory, market.Instances|
|InstanceId|uniqueidentifier||Instances|Da|—|Referință în market.Instances|

- (CharacterId,BattleId) → combat.Battles (CharacterId,BattleId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

- (CharacterId,ItemId) → market.Inventory (CharacterId,ItemId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

- (CharacterId,ItemId,InstanceId) → market.Instances (CharacterId,ItemId,InstanceId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## combat.Commands

Cheie de reluare a unei comenzi aplicate. PK (BattleId,Revision). UK (BattleId,RequestId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|BattleId|int|Da|Battles|Nu|—|Referință în combat.Battles|
|Revision|int|Da||Nu|0|Numărul comenzii acceptate|
|RequestId|uniqueidentifier|||Nu|—|Identificator stabil la retry|
|Operation|varchar(48)|||Nu|—|Operation · Commands|
|PayloadHash|binary(32)|||Nu|—|Amprentă a cererii canonice|
|CreatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Created At · Commands|

- (BattleId) → combat.Battles (BattleId). Validează BattleId pentru cheie de reluare a unei comenzi aplicate. DELETE/UPDATE NO ACTION.

## combat.Events

Istoric ordonat pentru log și animații. PK (BattleId,Revision,Position). UK (EventId).

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|BattleId|int|Da|Commands|Nu|—|Referință în combat.Commands|
|Revision|int|Da|Commands|Nu|0|Numărul comenzii acceptate|
|Position|int|Da||Nu|—|Ordine de la zero|
|EventId|uniqueidentifier|||Nu|—|Event Id · Events|
|Round|int|||Nu|—|Round · Events|
|Actor|varchar(48)|||Nu|—|Actor · Events|
|ActionCode|varchar(48)|||Nu|—|Action Code · Events|
|Payload|nvarchar(max)|||Nu|—|Detalii tipizate ale evenimentului|
|CreatedAt|datetime2(3)|||Nu|SYSUTCDATETIME()|Created At · Events|

- (BattleId,Revision) → combat.Commands (BattleId,Revision). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## combat.Rewards

O singură acordare pe victorie, cu valori cunoscute. PK (BattleId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|BattleId|int|Da|Battles|Nu|—|Referință în combat.Battles|
|CharacterId|int||Battles, OwnedCards|Nu|—|Referință în combat.Battles, cards.OwnedCards|
|Xp|int|||Nu|—|Xp · Rewards|
|Gold|int|||Nu|—|Monede întregi|
|CopyId|int||OwnedCards|Da|—|Referință în cards.OwnedCards|
|DamageDelta|int|||Nu|—|Damage Delta · Rewards|
|LevelsGained|int|||Nu|—|Levels Gained · Rewards|
|AwardedAt|datetime2(3)|||Nu|—|Awarded At · Rewards|

- (CharacterId,BattleId) → combat.Battles (CharacterId,BattleId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

- (CharacterId,CopyId) → cards.OwnedCards (CharacterId,CopyId). Păstrează identitatea și apartenența comună. DELETE/UPDATE NO ACTION.

## combat.ImportedWins

Victorii istorice fără snapshot final în exportul vechi. PK (LegacyBattleId). 

|Column|SQL Type|PK|FK|Nullable|Default|Description|
|---|---|---|---|---|---|---|
|LegacyBattleId|int|Da||Nu|—|Identificator ImportedWins|
|SessionId|int||Sessions|Nu|—|Referință în combat.Sessions|

- (SessionId) → combat.Sessions (SessionId). Validează SessionId pentru victorii istorice fără snapshot final în exportul vechi. DELETE/UPDATE NO ACTION.
