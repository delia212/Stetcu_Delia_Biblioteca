## 1. Întrebarea

6. Ce strategie de încărcare EF Core scalează la 10.000 de cărți? · timp, număr de interogări

## 2. Rezultatele

Pentru fiecare configurație, programul efectuează automat cinci rulări măsurate la pornirea aplicației și calculează timpul mediu de execuție și numărul mediu de interogări SQL.

| Configurația | Rezultate |
|---|---|
| C1 - Include | Timp mediu: 588,68 ms; Interogări SQL: 1 |
| C2 - Select | Timp mediu: 200,11 ms; Interogări SQL: 1 |
| C3 - AsSplitQuery | Timp mediu: 432,71 ms; Interogări SQL: 2 |

## 3. Concluzia și implementarea

* Configurația aleasă: C2 - Select.
* De ce: Această strategie a obținut cel mai mic timp mediu de execuție (200,11 ms), folosind o singură interogare SQL. Comparativ cu strategia C1, timpul de execuție a fost redus cu aproximativ 66%. Strategia Select preia doar informațiile necesare pentru afișarea catalogului, fără a încărca integral entitățile asociate.
* Unde este implementată în aplicație: În pagina „Catalog proiect”, accesibilă din meniul principal al aplicației Biblioteca. Pagina încarcă cele 10.000 de cărți folosind strategia C2 și afișează timpul de încărcare curent, numărul de interogări SQL și un tabel comparativ cu rezultatele celor trei strategii.

Fișiere utilizate în implementare:

- `ProjectData/carti_10000.csv` - setul de date.
- `Data/QueryCounterInterceptor.cs` - numărarea interogărilor SQL.
- `Data/ProjectDataImporter.cs` - importarea cărților din fișierul CSV în baza de date.
- `Services/EfCoreExperiment.cs` - testarea strategiilor și calcularea rezultatelor.
- `Controllers/ExperimentController.cs` - implementarea strategiei alese.
- `Views/Experiment/Index.cshtml` - afișarea catalogului și a rezultatelor.
- `Views/Shared/_Layout.cshtml` - adăugarea paginii în meniul principal.
- `Program.cs` - inițializarea bazei de date și rularea experimentului.
- `appsettings.json` - configurarea conexiunii la baza de date folosită.

 Paginarea se realizează în memorie, după încărcarea tuturor celor 10.000 de cărți.

## 4. Folosirea AI

* Instrumente folosite: ChatGPT.
* La ce pași: Am folosit ChatGPT pentru a înțelege mai bine diferențele dintre cele trei strategii EF Core, pentru sprijin în implementarea codului, inclusiv în realizarea și înțelegerea mecanismului de măsurare a performanței (`EfCoreExperiment.cs`) și de numărare a interogărilor SQL (`QueryCounterInterceptor.cs`), dar și pentru rezolvarea unor erori întâlnite pe parcursul implementării.
