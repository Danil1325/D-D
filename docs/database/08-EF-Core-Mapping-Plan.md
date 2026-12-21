# Integrare propusă · .NET 8

Fișiere viitoare, fără modificări în această etapă.

```
src/DnDGame.Infrastructure/
  Persistence/AshtoniaDbContext.cs
  Persistence/Configurations/{Auth,Hero,World,Cards,Market,Combat}/
  Persistence/Converters/BattleSnapshotMapper.cs
  Persistence/Seed/CatalogImporter.cs
  Persistence/Migrations/
  Repositories/
  Transactions/GameUnitOfWork.cs
  DependencyInjection.cs
```

Infrastructure referă BusinessLayer și Domain. API alege providerul prin configurare la pornire. Pachete EF Core SqlServer și Design din aceeași linie 8.x. AddDbContext scoped, UseSqlServer cu conexiunea Ashtonia din configurare externă. Un context per comandă. Nu înregistra contextul în singleton. În OnModelCreating aplică ApplyConfigurationsFromAssembly.

|Obiect|Mapare|
|---|---|
|Account și PlayerCharacter|Rânduri separate, HasOne + WithOne + HasForeignKey pe CharacterRow.AccountId. OwnerId și Account.CharacterId se proiectează. Nu seta CharacterId=AccountId.|
|Cataloage|ToTable cu schemă, HasKey, ValueGeneratedNever, HasMaxLength, conversii enum explicite. Citește AsNoTracking.|
|Chei compuse|HasAlternateKey pentru perechile din 04. HasForeignKey și HasPrincipalKey în aceeași ordine, DeleteBehavior.NoAction. Nu lăsa EF să creeze FK shadow.|
|BattleRow|Property(Version).IsRowVersion(). HasIndex(SessionId).IsUnique().HasFilter("[Status] = 0"). La Sessions setează HasFilter(null) pentru indexul unic CharacterId,LocationId, inclusiv null.|
|Document|Mapper explicit DTO v1 ↔ Battle + BattleDeck. Serializează în string nvarchar(max). Nu serializa navigări EF. Reasignează documentul la modificare.|
|Deck|Încarcă DeckCards în ordine cu OwnedCards, Cards și Effects. Proiectează Card cu bonusul copiei, păstrează CopyId în adapter.|
|Skills și Shop|Folosește coduri și enum existente. Mapare CharacterSkillUnlock.PlayerId și CharacterInventoryEntry.PlayerId la CharacterId.|

Implementează interfețele existente din BusinessLayer/Repositories/Interfaces. Pentru IBattleRepository și IBattleDeckRepository folosește aceeași instanță de agregat per context. Salvează numai după validarea întregii operații. Înlocuiește accesul direct al ArenaService la store printr-o interfață de coordonare Arena în BusinessLayer. Scoate filtrul ProfileSaveFilter numai pentru providerul SQL. Serviciile de calcul nu primesc DbContext.

Păstrează rutele /api/arena/{saves,active,start}, /api/arena/{id}/items/{itemId}, /api/battle/{id} și subrutele play-card, end-turn, roll-dice, log. Păstrează /api/character/current, /api/skills/current, /api/shop/current și contractele de autentificare. Compară DTO-uri serializate înainte și după. Păstrează repository-urile mock pentru teste. Verifică pe SQL Server real tranzacțiile, indexurile filtrate și rowversion.
