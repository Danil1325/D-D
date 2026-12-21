-- SQL Server 2019+ | baza goala AshtoniaDB, creata separat. Un singur batch.
IF DB_NAME() <> N'AshtoniaDB' THROW 51000, 'Select AshtoniaDB first', 1;
SET XACT_ABORT ON;
BEGIN TRAN;
EXEC(N'CREATE SCHEMA [auth] AUTHORIZATION dbo');
EXEC(N'CREATE SCHEMA [hero] AUTHORIZATION dbo');
EXEC(N'CREATE SCHEMA [world] AUTHORIZATION dbo');
EXEC(N'CREATE SCHEMA [cards] AUTHORIZATION dbo');
EXEC(N'CREATE SCHEMA [market] AUTHORIZATION dbo');
EXEC(N'CREATE SCHEMA [combat] AUTHORIZATION dbo');

CREATE TABLE [auth].[Accounts] (
    [AccountId] int IDENTITY(1,1) NOT NULL,
    [Username] nvarchar(120) NOT NULL,
    [NormalizedUsername] nvarchar(120) NOT NULL,
    [Email] nvarchar(320) NOT NULL,
    [NormalizedEmail] nvarchar(320) NOT NULL,
    [PasswordHash] nvarchar(2000) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [LastLoginAt] datetime2(3) NULL,
    [IsActive] bit NOT NULL DEFAULT (1),
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Accounts PRIMARY KEY ([AccountId]),
    CONSTRAINT UQ_Accounts0 UNIQUE ([NormalizedUsername]),
    CONSTRAINT UQ_Accounts1 UNIQUE ([NormalizedEmail])
);

CREATE TABLE [hero].[Races] (
    [RaceId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    CONSTRAINT PK_Races PRIMARY KEY ([RaceId]),
    CONSTRAINT UQ_Races0 UNIQUE ([Name])
);

CREATE TABLE [hero].[Classes] (
    [ClassId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [PrimaryAttribute] varchar(48) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    CONSTRAINT PK_Classes PRIMARY KEY ([ClassId]),
    CONSTRAINT UQ_Classes0 UNIQUE ([Name])
);

CREATE TABLE [hero].[Ranges] (
    [RaceId] int NOT NULL,
    [AttributeCode] varchar(48) NOT NULL,
    [MinValue] int NOT NULL,
    [MaxValue] int NOT NULL,
    CONSTRAINT PK_Ranges PRIMARY KEY ([RaceId], [AttributeCode]),
    CHECK (MinValue<=MaxValue),
    CONSTRAINT FK_Ranges_0 FOREIGN KEY ([RaceId]) REFERENCES [hero].[Races] ([RaceId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Portraits] (
    [RaceId] int NOT NULL,
    [ClassId] int NOT NULL,
    [AssetKey] nvarchar(2000) NOT NULL,
    CONSTRAINT PK_Portraits PRIMARY KEY ([RaceId], [ClassId]),
    CONSTRAINT FK_Portraits_0 FOREIGN KEY ([RaceId]) REFERENCES [hero].[Races] ([RaceId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Portraits_1 FOREIGN KEY ([ClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Traits] (
    [TraitId] int NOT NULL,
    [RaceId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [IconKey] nvarchar(2000) NOT NULL,
    CONSTRAINT PK_Traits PRIMARY KEY ([TraitId]),
    CONSTRAINT FK_Traits_0 FOREIGN KEY ([RaceId]) REFERENCES [hero].[Races] ([RaceId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Features] (
    [FeatureId] int NOT NULL,
    [ClassId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [LevelAcquired] int NOT NULL CHECK ([LevelAcquired]>0),
    CONSTRAINT PK_Features PRIMARY KEY ([FeatureId]),
    CONSTRAINT FK_Features_0 FOREIGN KEY ([ClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Levels] (
    [Level] int NOT NULL CHECK ([Level]>0),
    [XpThreshold] int NOT NULL CHECK ([XpThreshold]>=0),
    [PointsGained] int NOT NULL CHECK ([PointsGained]>=0),
    CONSTRAINT PK_Levels PRIMARY KEY ([Level])
);

CREATE TABLE [hero].[Characters] (
    [CharacterId] int IDENTITY(1,1) NOT NULL,
    [AccountId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [RaceId] int NOT NULL,
    [ClassId] int NOT NULL,
    [MaxHealth] int NOT NULL,
    [CurrentHealth] int NOT NULL CHECK ([CurrentHealth]>=0),
    [Strength] int NOT NULL,
    [Dexterity] int NOT NULL,
    [Intelligence] int NOT NULL,
    [Charisma] int NOT NULL,
    [Level] int NOT NULL,
    [CurrentXp] int NOT NULL CHECK ([CurrentXp]>=0),
    [SkillPoints] int NOT NULL CHECK ([SkillPoints]>=0),
    [Gold] int NOT NULL CHECK ([Gold]>=0),
    [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Characters PRIMARY KEY ([CharacterId]),
    CONSTRAINT UQ_Characters0 UNIQUE ([AccountId]),
    CHECK (MaxHealth>0 AND CurrentHealth<=MaxHealth),
    CONSTRAINT FK_Characters_0 FOREIGN KEY ([AccountId]) REFERENCES [auth].[Accounts] ([AccountId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Characters_1 FOREIGN KEY ([RaceId]) REFERENCES [hero].[Races] ([RaceId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Characters_2 FOREIGN KEY ([ClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Characters_3 FOREIGN KEY ([Level]) REFERENCES [hero].[Levels] ([Level]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Talents] (
    [TalentId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [MinLevel] int NOT NULL CHECK ([MinLevel]>0),
    [AttributeCode] varchar(48) NULL,
    [BonusValue] int NOT NULL,
    CONSTRAINT PK_Talents PRIMARY KEY ([TalentId])
);

CREATE TABLE [hero].[CharacterTalents] (
    [CharacterId] int NOT NULL,
    [TalentId] int NOT NULL,
    [AcquiredAtLevel] int NOT NULL CHECK ([AcquiredAtLevel]>0),
    CONSTRAINT PK_CharacterTalents PRIMARY KEY ([CharacterId], [TalentId]),
    CONSTRAINT FK_CharacterTalents_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_CharacterTalents_1 FOREIGN KEY ([TalentId]) REFERENCES [hero].[Talents] ([TalentId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Skills] (
    [SkillId] int NOT NULL,
    [Code] varchar(180) NOT NULL,
    [RaceId] int NOT NULL,
    [ClassId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [IconKey] nvarchar(2000) NOT NULL,
    [Category] int NOT NULL,
    [Cost] int NOT NULL CHECK ([Cost]>=0),
    [RequiredLevel] int NOT NULL CHECK ([RequiredLevel]>0),
    [MaxRank] int NOT NULL CHECK ([MaxRank]>0),
    CONSTRAINT PK_Skills PRIMARY KEY ([SkillId]),
    CONSTRAINT UQ_Skills0 UNIQUE ([Code]),
    CHECK (Category BETWEEN 1 AND 5),
    CONSTRAINT FK_Skills_0 FOREIGN KEY ([RaceId]) REFERENCES [hero].[Races] ([RaceId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Skills_1 FOREIGN KEY ([ClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Prerequisites] (
    [SkillId] int NOT NULL,
    [RequiredSkillId] int NOT NULL,
    CONSTRAINT PK_Prerequisites PRIMARY KEY ([SkillId], [RequiredSkillId]),
    CHECK (SkillId<>RequiredSkillId),
    CONSTRAINT FK_Prerequisites_0 FOREIGN KEY ([SkillId]) REFERENCES [hero].[Skills] ([SkillId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Prerequisites_1 FOREIGN KEY ([RequiredSkillId]) REFERENCES [hero].[Skills] ([SkillId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Unlocks] (
    [CharacterId] int NOT NULL,
    [SkillId] int NOT NULL,
    [CurrentRank] int NOT NULL CHECK ([CurrentRank]>0),
    [UnlockedAt] datetime2(3) NOT NULL,
    CONSTRAINT PK_Unlocks PRIMARY KEY ([CharacterId], [SkillId]),
    CONSTRAINT FK_Unlocks_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Unlocks_1 FOREIGN KEY ([SkillId]) REFERENCES [hero].[Skills] ([SkillId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[Achievements] (
    [AchievementId] int NOT NULL,
    [Code] varchar(180) NOT NULL,
    [Title] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [EventType] int NOT NULL,
    [TargetAmount] int NOT NULL CHECK ([TargetAmount]>0),
    CONSTRAINT PK_Achievements PRIMARY KEY ([AchievementId]),
    CONSTRAINT UQ_Achievements0 UNIQUE ([Code])
);

CREATE TABLE [hero].[Progress] (
    [CharacterId] int NOT NULL,
    [AchievementId] int NOT NULL,
    [CurrentAmount] int NOT NULL CHECK ([CurrentAmount]>=0),
    [CompletedAt] datetime2(3) NULL,
    CONSTRAINT PK_Progress PRIMARY KEY ([CharacterId], [AchievementId]),
    CONSTRAINT FK_Progress_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Progress_1 FOREIGN KEY ([AchievementId]) REFERENCES [hero].[Achievements] ([AchievementId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [hero].[AchievementEvents] (
    [CharacterId] int NOT NULL,
    [EventType] int NOT NULL,
    [EventKey] varchar(180) NOT NULL,
    [RecordedAt] datetime2(3) NOT NULL,
    CONSTRAINT PK_AchievementEvents PRIMARY KEY ([CharacterId], [EventType], [EventKey]),
    CONSTRAINT FK_AchievementEvents_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [world].[Locations] (
    [LocationId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [BackgroundKey] nvarchar(2000) NOT NULL,
    [MinLevel] int NOT NULL CHECK ([MinLevel]>0),
    [MaxLevel] int NOT NULL CHECK ([MaxLevel]>0),
    [IsSafe] bit NOT NULL DEFAULT (0),
    CONSTRAINT PK_Locations PRIMARY KEY ([LocationId]),
    CONSTRAINT UQ_Locations0 UNIQUE ([Name]),
    CHECK (MinLevel<=MaxLevel)
);

CREATE TABLE [world].[Enemies] (
    [EnemyId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Family] int NOT NULL,
    [Tier] int NOT NULL,
    [Health] int NOT NULL CHECK ([Health]>0),
    [Defense] int NOT NULL CHECK ([Defense]>=0),
    [AttackBonus] int NOT NULL,
    [DamageAmount] int NOT NULL CHECK ([DamageAmount]>=0),
    [XpReward] int NOT NULL CHECK ([XpReward]>=0),
    [AbilityText] nvarchar(2000) NOT NULL,
    [ImageKey] nvarchar(2000) NOT NULL,
    CONSTRAINT PK_Enemies PRIMARY KEY ([EnemyId])
);

CREATE TABLE [world].[Encounters] (
    [LocationId] int NOT NULL,
    [Position] int NOT NULL CHECK ([Position]>=0),
    [EnemyId] int NOT NULL,
    [Weight] int NOT NULL CHECK ([Weight]>0),
    [Difficulty] int NOT NULL CHECK ([Difficulty]>0),
    CONSTRAINT PK_Encounters PRIMARY KEY ([LocationId], [Position]),
    CONSTRAINT FK_Encounters_0 FOREIGN KEY ([LocationId]) REFERENCES [world].[Locations] ([LocationId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Encounters_1 FOREIGN KEY ([EnemyId]) REFERENCES [world].[Enemies] ([EnemyId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[Cards] (
    [CardId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [CardType] int NOT NULL,
    [Category] int NOT NULL,
    [Rarity] int NOT NULL,
    [BaseCost] int NOT NULL CHECK ([BaseCost]>=0),
    [RequiredLevel] int NOT NULL CHECK ([RequiredLevel]>0),
    [RequiredClassId] int NULL,
    [AssetKey] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL DEFAULT (1),
    CONSTRAINT PK_Cards PRIMARY KEY ([CardId]),
    CONSTRAINT FK_Cards_0 FOREIGN KEY ([RequiredClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[Effects] (
    [CardId] int NOT NULL,
    [Position] int NOT NULL CHECK ([Position]>=0),
    [EffectCode] varchar(48) NOT NULL,
    [TargetCode] varchar(48) NOT NULL,
    [Magnitude] int NOT NULL,
    [Duration] int NOT NULL CHECK ([Duration]>=0),
    [ScalingAttribute] varchar(48) NULL,
    [ConditionCode] varchar(48) NULL,
    CONSTRAINT PK_Effects PRIMARY KEY ([CardId], [Position]),
    CONSTRAINT FK_Effects_0 FOREIGN KEY ([CardId]) REFERENCES [cards].[Cards] ([CardId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[Starters] (
    [ClassId] int NOT NULL,
    [CardId] int NOT NULL,
    [Quantity] int NOT NULL CHECK ([Quantity]>0),
    CONSTRAINT PK_Starters PRIMARY KEY ([ClassId], [CardId]),
    CONSTRAINT FK_Starters_0 FOREIGN KEY ([ClassId]) REFERENCES [hero].[Classes] ([ClassId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Starters_1 FOREIGN KEY ([CardId]) REFERENCES [cards].[Cards] ([CardId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[Access] (
    [CharacterId] int NOT NULL,
    [CardId] int NOT NULL,
    [VisibilityRule] int NOT NULL,
    [UnlockedAt] datetime2(3) NULL,
    CONSTRAINT PK_Access PRIMARY KEY ([CharacterId], [CardId]),
    CONSTRAINT FK_Access_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Access_1 FOREIGN KEY ([CardId]) REFERENCES [cards].[Cards] ([CardId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[OwnedCards] (
    [CopyId] int IDENTITY(1,1) NOT NULL,
    [CharacterId] int NOT NULL,
    [CardId] int NOT NULL,
    [UpgradeLevel] int NOT NULL DEFAULT (0) CHECK ([UpgradeLevel]>=0),
    [DamageBonus] int NOT NULL,
    CONSTRAINT PK_OwnedCards PRIMARY KEY ([CopyId]),
    CONSTRAINT UQ_OwnedCards0 UNIQUE ([CharacterId], [CopyId]),
    CONSTRAINT FK_OwnedCards_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_OwnedCards_1 FOREIGN KEY ([CardId]) REFERENCES [cards].[Cards] ([CardId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[Decks] (
    [DeckId] int IDENTITY(1,1) NOT NULL,
    [CharacterId] int NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(2000) NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Decks PRIMARY KEY ([DeckId]),
    CONSTRAINT UQ_Decks0 UNIQUE ([CharacterId], [Name]),
    CONSTRAINT UQ_Decks1 UNIQUE ([CharacterId], [DeckId]),
    CONSTRAINT FK_Decks_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [cards].[DeckCards] (
    [CharacterId] int NOT NULL,
    [DeckId] int NOT NULL,
    [Position] int NOT NULL CHECK ([Position]>=0),
    [CopyId] int NOT NULL,
    CONSTRAINT PK_DeckCards PRIMARY KEY ([DeckId], [Position]),
    CONSTRAINT UQ_DeckCards0 UNIQUE ([DeckId], [CopyId]),
    CONSTRAINT FK_DeckCards_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_DeckCards_1 FOREIGN KEY ([CharacterId], [DeckId]) REFERENCES [cards].[Decks] ([CharacterId], [DeckId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_DeckCards_2 FOREIGN KEY ([CharacterId], [CopyId]) REFERENCES [cards].[OwnedCards] ([CharacterId], [CopyId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [market].[Items] (
    [ItemId] int NOT NULL,
    [Code] varchar(180) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Category] int NOT NULL,
    [AssetKey] nvarchar(2000) NOT NULL,
    [BuyPrice] int NOT NULL CHECK ([BuyPrice]>=0),
    [SellPrice] int NOT NULL CHECK ([SellPrice]>=0),
    [Stackable] bit NOT NULL,
    [IsActive] bit NOT NULL DEFAULT (1),
    CONSTRAINT PK_Items PRIMARY KEY ([ItemId]),
    CONSTRAINT UQ_Items0 UNIQUE ([Code]),
    CHECK (Category BETWEEN 1 AND 4 AND SellPrice<=BuyPrice)
);

CREATE TABLE [market].[ItemEffects] (
    [ItemId] int NOT NULL,
    [Position] int NOT NULL CHECK ([Position]>=0),
    [EffectCode] varchar(48) NOT NULL,
    [Magnitude] int NOT NULL,
    CONSTRAINT PK_ItemEffects PRIMARY KEY ([ItemId], [Position]),
    CONSTRAINT FK_ItemEffects_0 FOREIGN KEY ([ItemId]) REFERENCES [market].[Items] ([ItemId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [market].[Inventory] (
    [CharacterId] int NOT NULL,
    [ItemId] int NOT NULL,
    [Quantity] int NOT NULL CHECK ([Quantity]>=0),
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Inventory PRIMARY KEY ([CharacterId], [ItemId]),
    CONSTRAINT FK_Inventory_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Inventory_1 FOREIGN KEY ([ItemId]) REFERENCES [market].[Items] ([ItemId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [market].[Instances] (
    [InstanceId] uniqueidentifier NOT NULL,
    [CharacterId] int NOT NULL,
    [ItemId] int NOT NULL,
    CONSTRAINT PK_Instances PRIMARY KEY ([InstanceId]),
    CONSTRAINT UQ_Instances0 UNIQUE ([CharacterId], [ItemId], [InstanceId]),
    CONSTRAINT FK_Instances_0 FOREIGN KEY ([CharacterId], [ItemId]) REFERENCES [market].[Inventory] ([CharacterId], [ItemId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [market].[Transactions] (
    [TransactionId] int IDENTITY(1,1) NOT NULL,
    [CharacterId] int NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [Kind] varchar(48) NOT NULL,
    [BalanceBefore] int NOT NULL CHECK ([BalanceBefore]>=0),
    [BalanceAfter] int NOT NULL CHECK ([BalanceAfter]>=0),
    [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Transactions PRIMARY KEY ([TransactionId]),
    CONSTRAINT UQ_Transactions0 UNIQUE ([CharacterId], [RequestId]),
    CHECK (Kind IN ('Buy','Sell')),
    CONSTRAINT FK_Transactions_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [market].[Lines] (
    [TransactionId] int NOT NULL,
    [ItemId] int NOT NULL,
    [Quantity] int NOT NULL CHECK ([Quantity]>0),
    [UnitPrice] int NOT NULL CHECK ([UnitPrice]>=0),
    CONSTRAINT PK_Lines PRIMARY KEY ([TransactionId], [ItemId]),
    CONSTRAINT FK_Lines_0 FOREIGN KEY ([TransactionId]) REFERENCES [market].[Transactions] ([TransactionId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Lines_1 FOREIGN KEY ([ItemId]) REFERENCES [market].[Items] ([ItemId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Sessions] (
    [SessionId] int IDENTITY(1,1) NOT NULL,
    [CharacterId] int NOT NULL,
    [LocationId] int NULL,
    [StartedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Sessions PRIMARY KEY ([SessionId]),
    CONSTRAINT UQ_Sessions0 UNIQUE ([CharacterId], [LocationId]),
    CONSTRAINT UQ_Sessions1 UNIQUE ([CharacterId], [SessionId]),
    CONSTRAINT FK_Sessions_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Sessions_1 FOREIGN KEY ([LocationId]) REFERENCES [world].[Locations] ([LocationId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Battles] (
    [BattleId] int IDENTITY(1,1) NOT NULL,
    [CharacterId] int NOT NULL,
    [SessionId] int NOT NULL,
    [DeckId] int NOT NULL,
    [EnemyId] int NOT NULL,
    [Status] int NOT NULL CHECK ([Status]>=0),
    [Wave] int NOT NULL CHECK ([Wave]>=0),
    [RulesVersion] int NOT NULL CHECK ([RulesVersion]>0),
    [SnapshotVersion] int NOT NULL CHECK ([SnapshotVersion]>0),
    [Revision] int NOT NULL DEFAULT (0) CHECK ([Revision]>=0),
    [Snapshot] nvarchar(max) NOT NULL CHECK (ISJSON([Snapshot])=1),
    [StartedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [CompletedAt] datetime2(3) NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT PK_Battles PRIMARY KEY ([BattleId]),
    CONSTRAINT UQ_Battles0 UNIQUE ([CharacterId], [BattleId]),
    CHECK (Status IN (0,1,2,3) AND ((Status=0 AND CompletedAt IS NULL) OR (Status<>0 AND CompletedAt IS NOT NULL))),
    CONSTRAINT FK_Battles_0 FOREIGN KEY ([CharacterId]) REFERENCES [hero].[Characters] ([CharacterId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Battles_1 FOREIGN KEY ([EnemyId]) REFERENCES [world].[Enemies] ([EnemyId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Battles_2 FOREIGN KEY ([CharacterId], [SessionId]) REFERENCES [combat].[Sessions] ([CharacterId], [SessionId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Battles_3 FOREIGN KEY ([CharacterId], [DeckId]) REFERENCES [cards].[Decks] ([CharacterId], [DeckId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Equipment] (
    [CharacterId] int NOT NULL,
    [BattleId] int NOT NULL,
    [Slot] varchar(48) NOT NULL,
    [ItemId] int NOT NULL,
    [InstanceId] uniqueidentifier NULL,
    CONSTRAINT PK_Equipment PRIMARY KEY ([BattleId], [Slot]),
    CONSTRAINT UQ_Equipment0 UNIQUE ([BattleId], [ItemId]),
    CHECK (Slot IN ('Weapon','Armor','Amulet','Amulet2')),
    CONSTRAINT FK_Equipment_0 FOREIGN KEY ([CharacterId], [BattleId]) REFERENCES [combat].[Battles] ([CharacterId], [BattleId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Equipment_1 FOREIGN KEY ([CharacterId], [ItemId]) REFERENCES [market].[Inventory] ([CharacterId], [ItemId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Equipment_2 FOREIGN KEY ([CharacterId], [ItemId], [InstanceId]) REFERENCES [market].[Instances] ([CharacterId], [ItemId], [InstanceId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Commands] (
    [BattleId] int NOT NULL,
    [Revision] int NOT NULL DEFAULT (0) CHECK ([Revision]>=0),
    [RequestId] uniqueidentifier NOT NULL,
    [Operation] varchar(48) NOT NULL,
    [PayloadHash] binary(32) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Commands PRIMARY KEY ([BattleId], [Revision]),
    CONSTRAINT UQ_Commands0 UNIQUE ([BattleId], [RequestId]),
    CONSTRAINT FK_Commands_0 FOREIGN KEY ([BattleId]) REFERENCES [combat].[Battles] ([BattleId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Events] (
    [BattleId] int NOT NULL,
    [Revision] int NOT NULL DEFAULT (0) CHECK ([Revision]>=0),
    [Position] int NOT NULL CHECK ([Position]>=0),
    [EventId] uniqueidentifier NOT NULL,
    [Round] int NOT NULL CHECK ([Round]>0),
    [Actor] varchar(48) NOT NULL,
    [ActionCode] varchar(48) NOT NULL,
    [Payload] nvarchar(max) NOT NULL CHECK (ISJSON([Payload])=1),
    [CreatedAt] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Events PRIMARY KEY ([BattleId], [Revision], [Position]),
    CONSTRAINT UQ_Events0 UNIQUE ([EventId]),
    CONSTRAINT FK_Events_0 FOREIGN KEY ([BattleId], [Revision]) REFERENCES [combat].[Commands] ([BattleId], [Revision]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[Rewards] (
    [BattleId] int NOT NULL,
    [CharacterId] int NOT NULL,
    [Xp] int NOT NULL CHECK ([Xp]>=0),
    [Gold] int NOT NULL CHECK ([Gold]>=0),
    [CopyId] int NULL,
    [DamageDelta] int NOT NULL CHECK ([DamageDelta]>=0),
    [LevelsGained] int NOT NULL CHECK ([LevelsGained]>=0),
    [AwardedAt] datetime2(3) NOT NULL,
    CONSTRAINT PK_Rewards PRIMARY KEY ([BattleId]),
    CONSTRAINT FK_Rewards_0 FOREIGN KEY ([CharacterId], [BattleId]) REFERENCES [combat].[Battles] ([CharacterId], [BattleId]) ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Rewards_1 FOREIGN KEY ([CharacterId], [CopyId]) REFERENCES [cards].[OwnedCards] ([CharacterId], [CopyId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE TABLE [combat].[ImportedWins] (
    [LegacyBattleId] int NOT NULL,
    [SessionId] int NOT NULL,
    CONSTRAINT PK_ImportedWins PRIMARY KEY ([LegacyBattleId]),
    CONSTRAINT FK_ImportedWins_0 FOREIGN KEY ([SessionId]) REFERENCES [combat].[Sessions] ([SessionId]) ON DELETE NO ACTION ON UPDATE NO ACTION
);
COMMIT;
