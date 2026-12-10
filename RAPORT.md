## 1. Intrebarea

Tema 8: Ce strategie de chunking e cea mai buna?

Am vrut sa vad daca felul in care impart regulamentul in fragmente
schimba rezultatele cautarii. Am comparat trei variante:

| Configuratia | Cum impart regulamentul |
|---|---|
| C1 - sectiuni | Cate un fragment pentru fiecare sectiune. Este varianta de referinta ceruta. |
| C2 - propozitii | Cate un fragment pentru fiecare propozitie. Pastrez si titlul sectiunii. |
| C3 - doua-propozitii | Grupez cate doua propozitii consecutive din aceeasi sectiune. |

Pentru C3 am adaugat un mod nou in Chunker.cs. Folosesc Chunk(2)
ca sa grupez propozitiile. Daca ramane o singura propozitie la finalul
sectiunii, aceasta formeaza un fragment separat. Nu combin propozitii
din sectiuni diferite.

## 2. Rezultatele

### Ce date si setari am folosit

Am folosit regulament.md si intrebarile din eval_regulament.json,
din arhiva Proiect_date de pe Moodle.

Pentru evaluarea finala folosesc primele 30 de intrebari, asa cum cere
tema. Celelalte 10 sunt intrebari la care regulamentul nu contine
raspunsul si nu intra in experimentul meu.

Intre cele trei configuratii schimb doar modul de chunking.
Restul setarilor raman la fel:

- modelul de embeddings: embeddinggemma;
- vectori cu 768 de dimensiuni;
- comparare prin similaritate cosinus;
- cautare doar in regulament;
- cate 5 rezultate recuperate pentru fiecare intrebare;
- aceleasi intrebari si aceeasi metoda de evaluare.

Evaluarea se face din Biblioteca.Agent, cu optiunea 4.
Programul apeleaza direct cautarea in documente. Aici verific daca
gaseste sectiunea corecta, nu ce raspuns formuleaza chatbotul.

### Cum se calculeaza recall-ul

Fiecare intrebare are in expected titlul sectiunii unde se afla
raspunsul. Programul verifica daca titlul unui fragment gasit incepe
cu acel text.

recall@k = intrebari cu sectiunea corecta in primele k rezultate
           / total intrebari evaluate

De exemplu, daca la 4 din 5 intrebari sectiunea corecta este prima,
recall@1 este 4 / 5 = 0,8.

Programul calculeaza recall@1, recall@3 si recall@5 si rotunjeste
valorile la trei zecimale.

Scorul de similaritate afisat langa intrebare este scorul primului
rezultat. Nu este acelasi lucru cu recall-ul si nu inseamna procent
de raspuns corect.

### Cate fragmente obtin

| Configuratia | Fragmente | Lungimea medie in caractere |
|---|---:|---:|
| C1 - sectiuni | 13 | 307,7 |
| C2 - propozitii | 40 | 117,8 |
| C3 - doua-propozitii | 23 | 185,3 |

Media este calculata din lungimea textului fiecarui fragment.
Sunt incluse titlul adaugat in text, spatiile si semnele de punctuatie.
Am numarat doar fragmentele regulamentului, fara descrierile cartilor.

### Testul pe 5 intrebari

Am inceput cu primele 5 intrebari oficiale, ca sa verific daca
evaluarea functioneaza pentru toate cele trei configuratii.

| Configuratia | recall@1 | recall@3 | recall@5 |
|---|---:|---:|---:|
| C1 - sectiuni | 0,8 | 1 | 1 |
| C2 - propozitii | 0,8 | 1 | 1 |
| C3 - doua-propozitii | 0,8 | 1 | 1 |

La intrebarea despre permisul dat unui coleg, sectiunea corecta
a aparut pe locul 3 la C1 si pe locul 2 la C2 si C3.
Pozitia s-a schimbat, dar recall@3 a ramas la fel, pentru ca
sectiunea era in primele trei rezultate in toate cazurile.

Pe acest test rezultatele sunt egale. Nu pot spune inca daca
o strategie este mai buna doar din aceste cinci intrebari.

Am pastrat rezultatele in folderul results:

- C1-sectiuni-test5.json
- C2-propozitii-test5.json
- C3-doua-propozitii-test5.json

### Evaluarea pe 30 de intrebari

Am rulat cele trei configuratii pe aceleasi 30 de intrebari.

| Configuratia | recall@1 | recall@3 | recall@5 |
|---|---:|---:|---:|
| C1 - sectiuni | 0,833 | 0,900 | 0,933 |
| C2 - propozitii | 0,800 | 0,867 | 0,900 |
| C3 - doua-propozitii | 0,833 | 0,900 | 0,900 |

C1 a gasit sectiunea corecta in primele cinci rezultate pentru
28 din 30 de intrebari. C2 si C3 au gasit-o pentru 27 din 30.

La recall@1 si recall@3, C1 si C3 au rezultate egale.
C2 are valori putin mai mici la toate cele trei masuri.
Diferenta la recall@5 este de o singura intrebare.

Rezultatele detaliate sunt in folderul results:

- C1-sectiuni-30.json
- C2-propozitii-30.json
- C3-doua-propozitii-30.json

### Verificare suplimentara C4 - document

Am incercat si modul document, care uneste toate sectiunile
regulamentului intr-un singur fragment.

In Admin am obtinut un fragment cu lungimea de 4012 caractere.

Am rulat aceleasi 30 de intrebari, cu aceleasi setari de embeddings
si cautare. Evaluatorul a afisat:

| Configuratia | recall@1 | recall@3 | recall@5 |
|---|---:|---:|---:|
| C4 - document | 0 | 0 | 0 |

Am verificat si manual o cautare despre numarul de rezervari.
Programul a returnat intregul regulament, inclusiv sectiunea
care spune ca un cititor poate avea cel mult 3 rezervari active.

Zero apare deoarece evaluatorul verifica titlul fragmentului.
El asteapta un titlu de sectiune, dar C4 returneaza titlul general
„Regulamentul Bibliotecii (tot documentul)”.

Prin urmare, acest rezultat nu demonstreaza ca lipseste informatia.
Regula de evaluare folosita nu poate recunoaste sectiunea corecta
in acest mod de chunking. Cu filtrul regulament exista un singur
fragment candidat, deci cautarea returneaza acelasi document.

Pastrez C4 ca observatie suplimentara despre limita evaluatorului.
Alegerea configuratiei finale se bazeaza pe comparatia C1-C3,
unde titlurile permit identificarea sectiunilor asteptate.

Rezultatul este salvat in results/C4-document-30.json.

## 3. Concluzia si implementarea

Am ales C1 - sectiuni. A gasit sectiunea corecta in primele cinci
rezultate pentru 28 din 30 de intrebari, fata de 27 la C2 si C3.

La recall@1 si recall@3, C1 si C3 sunt la egalitate. Diferenta
este mica, de o singura intrebare la recall@5. Aleg C1 pentru
rezultatul obtinut si pentru ca foloseste doar 13 fragmente.

C4 ramane o verificare suplimentara. Scorul zero provine din
nepotrivirea titlului general cu regula evaluatorului, deci nu
il folosesc pentru a declara strategia document mai slaba.

Concluzia se aplica acestui regulament si acestor 30 de intrebari.
Nu inseamna ca sectiunile sunt cea mai buna alegere pentru orice text.

C1 este deja strategia implicita in DocumentIndex.cs, iar profilul
https foloseste aceasta configuratie.

In pagina Admin am adaugat un tabel care arata strategia folosita,
numarul de fragmente din regulament si lungimea lor medie.

Codul se afla in:

- Biblioteca/Rag/Chunker.cs - impartirea textului in fragmente;
- Biblioteca/Rag/DocumentIndex.cs - indexarea si calculul statisticilor;
- Biblioteca/Controllers/AdminController.cs - trimiterea statisticilor catre pagina;
- Biblioteca/Views/Admin/Index.cshtml - afisarea tabelului;
- Biblioteca/Properties/launchSettings.json - profilurile pentru alegerea strategiei;
- Biblioteca.Agent/Program.cs - evaluarea si salvarea rezultatelor;
- Biblioteca.Agent/eval.json - intrebarile folosite.

Cand schimb strategia, repornesc Biblioteca. Indexul se construieste
la pornire, deci simpla schimbare a profilului nu modifica aplicatia
care ruleaza deja.

## 4. Folosirea AI

Am folosit ChatGPT/Codex pentru explicatii despre codul de laborator,
ajutor la modificarile pentru C3 si pagina Admin, verificarea
fisierelor si discutarea rezultatelor. M-a ajutat si la redactarea
acestui raport.

Am introdus modificarile in Visual Studio si am rulat configuratiile
local. Cifrele trecute in raport sunt cele obtinute la rulare.