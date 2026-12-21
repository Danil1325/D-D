# Diagramă ERD · ASHTONIA

```mermaid
erDiagram
    Accounts ||--o| Characters : "AccountId"
    Characters ||--o{ Unlocks : "CharacterId"
    Skills ||--o{ Unlocks : "SkillId"
    Characters ||--o{ OwnedCards : "CharacterId"
    Cards ||--o{ OwnedCards : "CardId"
    Characters ||--o{ Decks : "CharacterId"
    Characters ||--o{ DeckCards : "CharacterId"
    Characters ||--o{ Inventory : "CharacterId"
    Items ||--o{ Inventory : "ItemId"
    Characters ||--o{ Sessions : "CharacterId"
    Locations |o--o{ Sessions : "LocationId"
    Characters ||--o{ Battles : "CharacterId"
    Enemies ||--o{ Battles : "EnemyId"
    Battles ||--o{ Commands : "BattleId"
    Decks ||--o{ DeckCards : "CharacterId,DeckId"
    OwnedCards ||--o{ DeckCards : "CharacterId,CopyId"
    Sessions ||--o{ Battles : "CharacterId,SessionId"
    Decks ||--o{ Battles : "CharacterId,DeckId"
    Battles ||--o{ Equipment : "CharacterId,BattleId"
    Inventory ||--o{ Equipment : "CharacterId,ItemId"
    Commands ||--o{ Events : "BattleId,Revision"
    Battles ||--o| Rewards : "CharacterId,BattleId"
    OwnedCards |o--o{ Rewards : "CharacterId,CopyId"
```

## auth

```mermaid
erDiagram
    Accounts {
        int AccountId PK
        nvarchar120 Username
        nvarchar120 NormalizedUsername UK
        nvarchar320 Email
        nvarchar320 NormalizedEmail UK
        nvarchar2000 PasswordHash
        datetime23 CreatedAt
        datetime23 UpdatedAt
        datetime23 LastLoginAt "nullable"
        bit IsActive
        rowversion Version
    }
```

## hero

```mermaid
erDiagram
    Races {
        int RaceId PK
        nvarchar120 Name UK
        nvarchar2000 Description
    }
    Classes {
        int ClassId PK
        nvarchar120 Name UK
        varchar48 PrimaryAttribute
        nvarchar2000 Description
    }
    Ranges {
        int RaceId PK, FK
        varchar48 AttributeCode PK
        int MinValue
        int MaxValue
    }
    Portraits {
        int RaceId PK, FK
        int ClassId PK, FK
        nvarchar2000 AssetKey
    }
    Traits {
        int TraitId PK
        int RaceId FK
        nvarchar120 Name
        nvarchar2000 Description
        nvarchar2000 IconKey
    }
    Features {
        int FeatureId PK
        int ClassId FK
        nvarchar120 Name
        nvarchar2000 Description
        int LevelAcquired
    }
    Levels {
        int Level PK
        int XpThreshold
        int PointsGained
    }
    Characters {
        int CharacterId PK
        int AccountId FK, UK
        nvarchar120 Name
        int RaceId FK
        int ClassId FK
        int MaxHealth
        int CurrentHealth
        int Strength
        int Dexterity
        int Intelligence
        int Charisma
        int Level FK
        int CurrentXp
        int SkillPoints
        int Gold
        datetime23 CreatedAt
        rowversion Version
    }
    Talents {
        int TalentId PK
        nvarchar120 Name
        nvarchar2000 Description
        int MinLevel
        varchar48 AttributeCode "nullable"
        int BonusValue
    }
    CharacterTalents {
        int CharacterId PK, FK
        int TalentId PK, FK
        int AcquiredAtLevel
    }
    Skills {
        int SkillId PK
        varchar180 Code UK
        int RaceId FK
        int ClassId FK
        nvarchar120 Name
        nvarchar2000 Description
        nvarchar2000 IconKey
        int Category
        int Cost
        int RequiredLevel
        int MaxRank
    }
    Prerequisites {
        int SkillId PK, FK
        int RequiredSkillId PK, FK
    }
    Unlocks {
        int CharacterId PK, FK
        int SkillId PK, FK
        int CurrentRank
        datetime23 UnlockedAt
    }
    Achievements {
        int AchievementId PK
        varchar180 Code UK
        nvarchar120 Title
        nvarchar2000 Description
        int EventType
        int TargetAmount
    }
    Progress {
        int CharacterId PK, FK
        int AchievementId PK, FK
        int CurrentAmount
        datetime23 CompletedAt "nullable"
    }
    AchievementEvents {
        int CharacterId PK, FK
        int EventType PK
        varchar180 EventKey PK
        datetime23 RecordedAt
    }
    Races ||--o{ Ranges : "RaceId"
    Races ||--o{ Portraits : "RaceId"
    Classes ||--o{ Portraits : "ClassId"
    Races ||--o{ Traits : "RaceId"
    Classes ||--o{ Features : "ClassId"
    Accounts ||--o| Characters : "AccountId"
    Races ||--o{ Characters : "RaceId"
    Classes ||--o{ Characters : "ClassId"
    Levels ||--o{ Characters : "Level"
    Characters ||--o{ CharacterTalents : "CharacterId"
    Talents ||--o{ CharacterTalents : "TalentId"
    Races ||--o{ Skills : "RaceId"
    Classes ||--o{ Skills : "ClassId"
    Skills ||--o{ Prerequisites : "SkillId"
    Skills ||--o{ Prerequisites : "RequiredSkillId"
    Characters ||--o{ Unlocks : "CharacterId"
    Skills ||--o{ Unlocks : "SkillId"
    Characters ||--o{ Progress : "CharacterId"
    Achievements ||--o{ Progress : "AchievementId"
    Characters ||--o{ AchievementEvents : "CharacterId"
```

## world

```mermaid
erDiagram
    Locations {
        int LocationId PK
        nvarchar120 Name UK
        nvarchar2000 BackgroundKey
        int MinLevel
        int MaxLevel
        bit IsSafe
    }
    Enemies {
        int EnemyId PK
        nvarchar120 Name
        int Family
        int Tier
        int Health
        int Defense
        int AttackBonus
        int DamageAmount
        int XpReward
        nvarchar2000 AbilityText
        nvarchar2000 ImageKey
    }
    Encounters {
        int LocationId PK, FK
        int Position PK
        int EnemyId FK
        int Weight
        int Difficulty
    }
    Locations ||--o{ Encounters : "LocationId"
    Enemies ||--o{ Encounters : "EnemyId"
```

## cards

```mermaid
erDiagram
    Cards {
        int CardId PK
        nvarchar120 Name
        nvarchar2000 Description
        int CardType
        int Category
        int Rarity
        int BaseCost
        int RequiredLevel
        int RequiredClassId FK "nullable"
        nvarchar2000 AssetKey "nullable"
        bit IsActive
    }
    Effects {
        int CardId PK, FK
        int Position PK
        varchar48 EffectCode
        varchar48 TargetCode
        int Magnitude
        int Duration
        varchar48 ScalingAttribute "nullable"
        varchar48 ConditionCode "nullable"
    }
    Starters {
        int ClassId PK, FK
        int CardId PK, FK
        int Quantity
    }
    Access {
        int CharacterId PK, FK
        int CardId PK, FK
        int VisibilityRule
        datetime23 UnlockedAt "nullable"
    }
    OwnedCards {
        int CopyId PK
        int CharacterId FK
        int CardId FK
        int UpgradeLevel
        int DamageBonus
    }
    Decks {
        int DeckId PK
        int CharacterId FK
        nvarchar120 Name
        nvarchar2000 Description
        rowversion Version
    }
    DeckCards {
        int CharacterId FK
        int DeckId PK, FK
        int Position PK
        int CopyId FK
    }
    Classes |o--o{ Cards : "RequiredClassId"
    Cards ||--o{ Effects : "CardId"
    Classes ||--o{ Starters : "ClassId"
    Cards ||--o{ Starters : "CardId"
    Characters ||--o{ Access : "CharacterId"
    Cards ||--o{ Access : "CardId"
    Characters ||--o{ OwnedCards : "CharacterId"
    Cards ||--o{ OwnedCards : "CardId"
    Characters ||--o{ Decks : "CharacterId"
    Characters ||--o{ DeckCards : "CharacterId"
    Decks ||--o{ DeckCards : "CharacterId,DeckId"
    OwnedCards ||--o{ DeckCards : "CharacterId,CopyId"
```

## market

```mermaid
erDiagram
    Items {
        int ItemId PK
        varchar180 Code UK
        nvarchar120 Name
        int Category
        nvarchar2000 AssetKey
        int BuyPrice
        int SellPrice
        bit Stackable
        bit IsActive
    }
    ItemEffects {
        int ItemId PK, FK
        int Position PK
        varchar48 EffectCode
        int Magnitude
    }
    Inventory {
        int CharacterId PK, FK
        int ItemId PK, FK
        int Quantity
        rowversion Version
    }
    Instances {
        uniqueidentifier InstanceId PK
        int CharacterId FK
        int ItemId FK
    }
    Transactions {
        int TransactionId PK
        int CharacterId FK
        uniqueidentifier RequestId
        varchar48 Kind
        int BalanceBefore
        int BalanceAfter
        datetime23 CreatedAt
    }
    Lines {
        int TransactionId PK, FK
        int ItemId PK, FK
        int Quantity
        int UnitPrice
    }
    Items ||--o{ ItemEffects : "ItemId"
    Characters ||--o{ Inventory : "CharacterId"
    Items ||--o{ Inventory : "ItemId"
    Characters ||--o{ Transactions : "CharacterId"
    Transactions ||--o{ Lines : "TransactionId"
    Items ||--o{ Lines : "ItemId"
    Inventory ||--o{ Instances : "CharacterId,ItemId"
```

## combat

```mermaid
erDiagram
    Sessions {
        int SessionId PK
        int CharacterId FK
        int LocationId FK "nullable"
        datetime23 StartedAt
        rowversion Version
    }
    Battles {
        int BattleId PK
        int CharacterId FK
        int SessionId FK
        int DeckId FK
        int EnemyId FK
        int Status
        int Wave
        int RulesVersion
        int SnapshotVersion
        int Revision
        nvarcharmax Snapshot
        datetime23 StartedAt
        datetime23 CompletedAt "nullable"
        rowversion Version
    }
    Equipment {
        int CharacterId FK
        int BattleId PK, FK
        varchar48 Slot PK
        int ItemId FK
        uniqueidentifier InstanceId FK "nullable"
    }
    Commands {
        int BattleId PK, FK
        int Revision PK
        uniqueidentifier RequestId
        varchar48 Operation
        binary32 PayloadHash
        datetime23 CreatedAt
    }
    Events {
        int BattleId PK, FK
        int Revision PK, FK
        int Position PK
        uniqueidentifier EventId UK
        int Round
        varchar48 Actor
        varchar48 ActionCode
        nvarcharmax Payload
        datetime23 CreatedAt
    }
    Rewards {
        int BattleId PK, FK
        int CharacterId FK
        int Xp
        int Gold
        int CopyId FK "nullable"
        int DamageDelta
        int LevelsGained
        datetime23 AwardedAt
    }
    ImportedWins {
        int LegacyBattleId PK
        int SessionId FK
    }
    Characters ||--o{ Sessions : "CharacterId"
    Locations |o--o{ Sessions : "LocationId"
    Characters ||--o{ Battles : "CharacterId"
    Enemies ||--o{ Battles : "EnemyId"
    Battles ||--o{ Commands : "BattleId"
    Sessions ||--o{ ImportedWins : "SessionId"
    Sessions ||--o{ Battles : "CharacterId,SessionId"
    Decks ||--o{ Battles : "CharacterId,DeckId"
    Battles ||--o{ Equipment : "CharacterId,BattleId"
    Inventory ||--o{ Equipment : "CharacterId,ItemId"
    Instances |o--o{ Equipment : "CharacterId,ItemId,InstanceId"
    Commands ||--o{ Events : "BattleId,Revision"
    Battles ||--o| Rewards : "CharacterId,BattleId"
    OwnedCards |o--o{ Rewards : "CharacterId,CopyId"
```
