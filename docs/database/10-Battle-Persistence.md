# Salvarea unei lupte

|Model|Reluare|Cost sau risc|
|---|---|---|
|Relațional integral|Join între tură, efecte, cărți și participanți|Multe mutații pentru reordonarea mâinii|
|JSON integral|O singură citire|Filtrarea salvărilor și unicitatea recompenselor devin fragile|
|Event sourcing|Replay de la primul eveniment|Necesită versiuni istorice ale motorului, evenimente complete și RNG reproductibil|
|Hibrid ales|Antet SQL, document curent, jurnal incremental|Rescrie numai documentul duelului la o mutare|

**Autoritate.** Sessions stabilește eroul și harta. Battles păstrează adversarul, pachetul, valul, regulile, revizia și rezultatul. Echiparea se citește din Equipment. Rewards stabilește dacă victoria a plătit. Jurnalul nu este necesar pentru refacerea mâinii. Snapshot conține restul stării. Nu salva aceeași valoare drept autoritate în două locuri.

```mermaid
stateDiagram-v2
    [*] --> TurnStart
    TurnStart --> DrawResource
    DrawResource --> ActionSelection
    ActionSelection --> CardPlay
    CardPlay --> TwoDiceResolution : atac v2
    CardPlay --> EffectResolution : suport
    TwoDiceResolution --> EffectResolution
    EffectResolution --> ActionSelection : mai există acțiuni
    ActionSelection --> StatusTick : end turn
    StatusTick --> EndTurn
    EndTurn --> TurnStart
    EffectResolution --> Terminal : HP zero
    StatusTick --> Terminal : HP zero
    Terminal --> [*]
```

Diagrama descrie puncte logice. Respectă ordinea reală a motorului, inclusiv efectele de început și verificarea morții înaintea următorului atac. Commit numai după o comandă completă, inclusiv răspunsul automat al inamicului. În caz de întrerupere se revine la ultima revizie confirmată.

## Contract SnapshotVersion 1

|Câmp|Conținut obligatoriu|
|---|---|
|phase, currentRound, currentTurn, firstTurn, initiativeOrder|Punct stabil, număr, actor activ și ordinea rezolvată|
|hero|HP și maxim, energie și maxim, blocaj, PrimaryStat, TalentBonus, AttackBonus, BlockBonus, HealingBonus, EnergyBonus fixate la start|
|enemy|HP curent și maxim scalat, blocaj, apărare, atac și damage după ForArena. Nu recalcula dintr-un catalog modificat.|
|cards|Dicționar după CardInstanceId GUID cu CopyId, CardId, cost de bază, magnitudine, efecte, țintă, TemporaryCostModifier și TemporaryDamageModifier|
|hand, drawPile, discardPile|Liste de GUID în ordinea exactă din BattleDeck. Menține capătul din care extrage DeckEngine. TotalCardsDrawn și TotalCardsDiscarded separat.|
|activeEffects|Ordine, EffectInstanceId, Type, Target, Value, Duration, StackCount. Tipuri acceptate Burn, Poison, Strength, DefenseUp, Weak, Vulnerable.|
|lastCheck|Null sau first, second, modifier, difficulty, outcome. Pentru v1 păstrează CombatDice, DiceRollsRemaining și DiceConsumed.|
|catalogVersion, rng|Versiune catalog. RNG null când nu există generator exportabil. Altfel algoritm, versiune, stare și contor.|

La citire validează schema, identificatorii și intervalele. Un GUID activ trebuie să apară exact într-o zonă. Nu reamesteca. Reconstruiește bonusurile de echipament din sloturi folosind regulile versiunii. Actualizează abilitățile numai la duel nou. O versiune necunoscută se păstrează intactă și se raportează. ISJSON validează doar sintaxa.

Events păstrează actor, acțiune, rundă, ordinea în comandă și EventId. Payload are versiune, carte, zaruri, rezultat, damage, healing și efecte după tip. Salvează rezultatele reale ale zarurilor. Fără starea RNG, următoarea aruncare nu este garantat identică după restart.

## Interogare Load Game

```sql
SELECT b.BattleId, s.LocationId,
       TRY_CONVERT(int,JSON_VALUE(b.Snapshot,'$.currentRound')) AS [Round]
FROM hero.Characters AS c
JOIN combat.Sessions AS s ON s.CharacterId=c.CharacterId
JOIN combat.Battles AS b ON b.SessionId=s.SessionId AND b.CharacterId=c.CharacterId
WHERE c.AccountId=@AuthenticatedAccountId AND b.Status=0 AND s.LocationId IS NOT NULL
ORDER BY b.BattleId DESC;
```

Reverifică proprietatea la GET și la fiecare mutație. Un singur SessionId per (CharacterId, LocationId) și UX_ActiveSession garantează maximum un duel activ pe locație. Numără victoriile din ImportedWins și Rewards prin Battles pentru aceeași sesiune, fără dubluri. Valul rămâne constant pe durata duelului.
