-- Run once after the reference import. Re-running never overwrites live data.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'world.CatalogDetails',N'U') IS NULL
BEGIN
    CREATE TABLE world.CatalogDetails (
        Collection varchar(64) NOT NULL,
        Position int NOT NULL,
        Payload nvarchar(max) NOT NULL CHECK (ISJSON(Payload)=1),
        CONSTRAINT PK_CatalogDetails PRIMARY KEY (Collection,Position)
    );
    INSERT world.CatalogDetails(Collection,Position,Payload)
    SELECT section.[key], CONVERT(int,entry.[key]), entry.value
    FROM seed.MockDataArchive a
    CROSS APPLY OPENJSON(a.Payload) section
    CROSS APPLY OPENJSON(CASE WHEN section.type=5 THEN section.value ELSE N'{}' END,'$."$values"') entry
    WHERE a.SeedId=1 AND section.[key] IN ('Races','Classes','Cards','Enemies',
        'Locations','LocationDefinitions','LocationEncounterDefinitions','Quests','StoryScenes',
        'Adventures','StoryNodes','Choices','CollectionEntries');
    IF (SELECT COUNT(DISTINCT Collection) FROM world.CatalogDetails)<>13
        THROW 51001,'Incomplete catalog import',1;
END;
IF OBJECT_ID(N'hero.GameProgress',N'U') IS NULL
    CREATE TABLE hero.GameProgress (
        CharacterId int PRIMARY KEY REFERENCES hero.Characters(CharacterId),
        Payload nvarchar(max) NOT NULL CHECK (ISJSON(Payload)=1),
        Version rowversion NOT NULL
    );
COMMIT;
