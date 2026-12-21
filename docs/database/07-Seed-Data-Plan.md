# Date de referință

Import în ordine FK din DnDGame.MockData/SeedData, completat din ArenaRules și ArenaService. Rulează validarea pe staging înainte de publicare. Folosește chei explicite, UPDATE doar la diferențe și INSERT pentru lipsuri. Respinge coliziuni ID–cod. Nu șterge definițiile referite. Înregistrează versiunea catalogului în snapshot.

1. RaceSeedData → Races, Traits, Ranges. Pentru Health/STR/DEX/INT/CHA verifică Human 15–20/8–12/8–12/8–12/8–12, Elf 12–16/6–10/12–18/9–14/8–13, Orc 16–22/13–18/7–11/5–9/6–10, Dwarf 18–24/10–15/6–10/7–11/6–10.
2. Classes 1 Healer INT, 2 Warrior STR, 3 Magician INT, 4 Bard CHA. Mage este alias UI. Importă portretele, trăsăturile și talentele. Levels începe la 1 cu prag 0. Pentru nivelul N+1 citește ExperienceThresholds[N] și SkillPointsPerLevel.
3. SkillSeedData → Skills, păstrează Code, IconKey, Cost, Category. MaxRank=1 și RequiredLevel=1 când nu există restricție. Nu inventa prerequisite din ordinea vizuală. Arena aplică per nod Combat +1 atac, Defense +1 blocaj, Magic +1 verificare, Survival +2 vindecare, Utility +1 energie.
4. Enemies înainte de Encounters. Ordinea de la zero este contractuală. La N victorii se alege poziția N modulo 3. Weight și Difficulty pornesc la 1 și nu schimbă rotația v2.

|LocationId|Zonă|EnemyId în ordine|
|---|---|---|
|1|Ashtonia|7,13,16|
|2|Darkstorm Keep|19,2,20|
|3|Hero's Overlook|4,1,19|
|4|Misthaven Port|7,19,5|
|5|Oakhaven|4,5,16|
|6|The Bone Peaks|1,7,10|
|7|Whispering Woods|4,7,19|

Locația null este arena implicită 4,1,5. Nu introduce ID fals pentru ea.
5. EnsureStarterCatalog → Cards, Effects, Starters. Câte patru exemplare din fiecare ID. Healer 10011/10012/10003/10004/10013. Warrior 10001–10005. Magician 10031/10032/10004/10033/10034. Bard 10041/10042/10003/10043/10044. BaseDamage se traduce în magnitudinea efectului inclusiv la vindecare. Verifică exact 20 per clasă și minimum un atac.
6. ShopSeedData → Items și ItemEffects. Codurile se compară cu marketItems din frontend. Categorii 1 armă, 2 armură, 3 poțiuni, 4 artefacte. Prețul este cel din backend. Importă apoi Achievements. A doua rulare trebuie să producă zero diferențe. Nu include conturi sau parole de test.
