# Tranzacții și concurență

Un singur SaveChanges tranzacțional sau BeginTransaction explicit pentru mai multe salvări. În SQL folosește XACT_ABORT ON, TRY/CATCH, rollback la XACT_STATE() diferit de zero și THROW. Fără I/O HTTP în tranzacție.

## Ordine de lucru

1. Identifică eroul din contul autentificat. Serializează mutațiile aceluiași erou prin citirea Characters cu UPDLOCK,HOLDLOCK pe PK. Pentru operații multiple păstrează ordinea erou → sesiune → dueluri în ordine ID → inventar în ordine ItemId → copii și progres. Citirile de stare trebuie să vadă o singură revizie, printr-o tranzacție snapshot configurată sau blocare consistentă.
2. Pentru o comandă cu RequestId cunoscut, verifică Operation și PayloadHash. Același conținut returnează starea curentă și revizia acceptată fără rerulare. Conținut diferit produce conflict. Pentru compatibilitate, propune Idempotency-Key și If-Match ca antete opționale. Fără o cheie stabilă între retry-uri nu promite deduplicarea a două acțiuni identice intenționate. PK Rewards rămâne obligatorie.
3. Verifică Status, tura, revizia, proprietatea cărții, energia și ținta. Evaluează în motor pe o copie. Scrie modificările cu WHERE BattleId=@id AND CharacterId=@hero AND Version=@expected AND Status=0. Exact un rând trebuie afectat. Altfel rollback și recitire, fără altă aruncare automată.
4. Incrementează Revision o singură dată. Inserează Commands și Events ordonate. Pentru prima comandă Start folosește revizia 0. Salvează toate modificările înainte de răspuns. La excepție revino la starea anterioară și abandonează contextul EF.

## Invariante între tabele

|Operație|Garanție SQL și verificare în serviciu|
|---|---|
|New Game|Caută sesiunea sub lock. Dacă ReplaceBattleId este exact duelul activ al eroului, marchează abandon și salvează înainte de INSERT în aceeași tranzacție. La eroare rollback restabilește duelul. Altfel reia duelul existent.|
|Victorie|Doar tranziția 0→1 poate crea Rewards. Verifică absența LegacyBattleId în ImportedWins. PK BattleId blochează dublarea. În aceeași tranzacție actualizează XP, Level, SkillPoints, Gold, DamageBonus și AchievementEvents. Înfrângerea și abandonul nu plătesc.|
|Upgrade|Alege instanța din pachetul folosit, departajează după Position. FK compusă verifică eroul. Nu modifica definiția globală sau copiile din alte dueluri.|
|Skill|Verifică RaceId, ClassId, nivel, prerechizite și MaxRank. Decrementează condiționat unde SkillPoints >= Cost. PK Unlocks protejează prima inserare. La editarea catalogului validează DAG prin sortare topologică în tranzacție, inclusiv cicluri indirecte.|
|Buy/Sell|Agregă liniile duplicate și calculează cu bigint înainte de conversia la int. Preț exclusiv din Items. UPDATE condiționat pe sold și cantitate. Bon și Lines în aceeași tranzacție. Verifică diferența soldurilor față de suma liniilor. La retry compară Kind și liniile normalizate folosind (CharacterId,RequestId).|
|Echipare|FK la Inventory și, pentru obiect unic, la Instances. Verifică Quantity > 0, compatibilitatea slotului, instanța obligatorie pentru unicat și duel activ. În Arena aceeași definiție poate ocupa un singur slot pe duel.|
|Consum|Vindecare +10 limitată la HP maxim, energie +2 limitată la maxim, alte poțiuni +5 block conform codului. Fără efect util nu debita. Scade Quantity doar dacă >0.|
|Ultima vânzare|Dezechipează din toate duelurile active ale eroului, actualizează reviziile și logurile, apoi scade stocul. La finalul duelului mută lista de sloturi în evenimentul final și eliberează Equipment. Păstrează rândul Inventory la zero cât timp e referit.|

CHECK validează un singur rând. Starea terminală, pragurile, suma liniilor, alocarea copiilor și ciclurile cer validare în unitatea de lucru. Erorile 2601/2627 se clasifică după index, nu se tratează toate ca succes. La deadlock se reia unitatea numai cu aceeași cheie și după verificarea rezultatului.
