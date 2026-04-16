# Alerta DevOps — FAHHHHHHHH! 🌪️

Você já mergeou uma feature linda, empurrou pro "Aguardando Merge", e o PR ficou lá mofando uma semana porque ninguém viu? Pois é. Esse app **não** deixa isso acontecer.

É um monitor desktop (WinForms / .NET 8) que fica de olho nas colunas do seu board do Azure DevOps. Quando um card entra numa coluna que você tá esperando — **FAHHHHHH!** — toca um som constrangedor, sobe um popup no meio da sua tela com um meme e te mostra o que caiu lá. Não tem como ignorar. É esse o ponto.

## Telas

### A tela principal (onde você configura o drama)
![App principal](docs/images/app-main.png)

### O alerta (a hora do FAHHHH)
![Popup de alerta](docs/images/notification-popup.png)

## O que ele faz

- **Login pelo browser** — nada de PAT, nada de copiar token, nada de "ih, expirou". Você entra na sua conta Microsoft do jeito que já tá acostumado
- **Descobre tudo sozinho** — organizações, projetos, teams, boards, colunas e membros do team; tudo vem dropado em dropdowns depois do login
- **Multi-coluna** — marca uma ou várias colunas do board pra ficar de olho ao mesmo tempo
- **Filtro de responsável** — só quer saber dos cards do Zézinho? Marca só o Zézinho. Também tem a opção **"(Sem responsável)"** pra caçar aquele item órfão que ninguém assumiu
- **Diff inteligente** — primeiro check é baseline (não dispara FAHHHH à toa); dali pra frente só alerta se aparecer ID novo
- **Notificação que não dá pra ignorar:**
  - Som em alto volume (🗣️ `fahhhhhhhhhhhhhh.mp3`)
  - Popup **TopMost** centralizado na tela
  - Banner com meme no topo porque por que não
  - Lista dos itens novos (ID, tipo, coluna, título, responsável)
  - Balão na bandeja do Windows se você tiver minimizado
- **Roda em background** — manda pra bandeja e esquece que existe (até o próximo FAHHHH)

## Stack

- .NET 8 (Windows)
- WinForms pra UI (sim, ainda funciona, e muito bem)
- WPF só emprestando o `MediaPlayer` pra tocar MP3 (o `SoundPlayer` do WinForms só toca WAV, então alugamos)
- [MSAL.NET](https://learn.microsoft.com/dotnet/api/overview/msal) pro login OAuth2
- Azure DevOps REST API 7.1

## Como funciona a autenticação (a parte meio hacker ética)

A gente **não registrou** um app no Entra ID. Ao invés disso, usamos o **client ID público do Azure CLI** (`04b07795-8ddb-461a-bbee-02f9e1bf7b46`) — ele já vem pré-consentido pra falar com Azure DevOps, e é um truque conhecido da comunidade pra ferramentas pessoais. Se a Microsoft um dia trocar esse ID, a gente chora e atualiza.

O fluxo completo:

1. Clica **Login no DevOps** → abre seu browser padrão
2. Você entra na conta Microsoft que usa no DevOps
3. Browser redireciona pra `http://localhost:<porta-aleatória>` → MSAL captura o authorization code
4. Troca por **access token** + **refresh token**
5. Tokens são serializados e **criptografados via DPAPI** em `%APPDATA%\AlertaDevopsFahhhh\msal.cache`
6. Access token vale ~1h, mas não se preocupa: antes de cada request chamamos `AcquireTokenSilent` e o MSAL renova sozinho usando o refresh token

**Copiou o `msal.cache` pra outra máquina?** Não adianta. DPAPI é scope `CurrentUser`, só seu usuário Windows na sua máquina consegue decriptar. Segurança por indolência do sistema operacional. 💙

## Como funciona a detecção (a parte chata mas importante)

Cada tick do timer faz o seguinte ritual:

1. Monta uma **WIQL** scopada no team:
   ```sql
   SELECT [System.Id] FROM WorkItems
   WHERE [System.TeamProject] = @project
     AND [System.BoardColumn] IN ('col1', 'col2', ...)
     AND [System.WorkItemType] IN ('Bug', 'User Story', ...)  -- tipos do board escolhido
     AND ([System.AreaPath] UNDER 'Projeto X\Bug' OR ...)     -- areas do team
   ```
2. POST em `/{org}/{project}/{team}/_apis/wit/wiql` → volta uma lista de IDs
3. POST em `/{org}/_apis/wit/workitemsbatch` pra pegar os campos (Title, Type, Column, AssignedTo)
   - **Em lotes de 200** porque o endpoint tem esse limite e te devolve 500 se você passar
4. Aplica filtro client-side de responsável (os marcadinhos do CheckedListBox)
5. Compara os IDs com o snapshot anterior (`_knownIds`)
6. IDs novos → **FAHHHHHH** 🔊 + popup
7. Primeiro tick é só baseline — não tocaria FAHHHH pra cada item já existente, você ia enlouquecer

### Por que três filtros diferentes (board + área + tipo)?

Porque o Azure DevOps é estranho. `[System.BoardColumn]` não é qualificado por qual board, então se o seu team tem board **Stories** e board **Bugs**, e ambos têm a coluna "Aguardando Merge", a WIQL traz os dois. Mas a UI do DevOps só te mostra um deles por vez, porque cada team filtra pelo `AreaPath` dele, e cada board filtra pelos work item types dele. A gente replica essa lógica combinando:

- **Tipos do board** — pegamos do `allowedMappings` em `/_apis/work/boards/{board}`
- **Area paths do team** — pegamos de `/_apis/work/teamsettings/teamfieldvalues`
- **Colunas marcadas** — o que você escolheu

Tudo carregado automaticamente quando você seleciona Team → Board. Você nem vê, só funciona.

## Build

Precisa do .NET 8 SDK.

```bash
cd AlertaDevopsFahhhh.Frm
dotnet build
dotnet run
```

Ou abre o `AlertaDevopsFahhhh.slnx` no Visual Studio / Rider e manda bala.

## Como usar

1. **Login no DevOps** → browser abre, você faz sua parte
2. **Carregar** do lado de Organização → lista de orgs do seu acesso
3. Escolhe **Organização** → projetos aparecem sozinhos
4. Escolhe **Projeto** → teams aparecem sozinhos
5. Escolhe **Team** → boards e membros aparecem sozinhos
6. Escolhe **Board** (ex: `Bugs`) → colunas aparecem no CheckedListBox
7. Marca as **Colunas** que te interessam (`Aguardando Merge` provavelmente 😉)
8. (Opcional) Marca os **Responsáveis** — deixar tudo desmarcado OU tudo marcado significa "qualquer pessoa, sem filtro"
9. Define o **Intervalo (min)** — 5 é um bom default
10. (Opcional) Marca **Minimizar para bandeja ao iniciar** se você não quer a janela te encarando
11. **Iniciar Monitoramento** → bem-vindo ao suspense

## Onde as coisas ficam guardadas

| Coisa | Lugar |
|---|---|
| Suas preferências (org, projeto, team, board, colunas, responsáveis, intervalo) | `%APPDATA%\AlertaDevopsFahhhh\settings.json` |
| Sessão MSAL (refresh token criptografado) | `%APPDATA%\AlertaDevopsFahhhh\msal.cache` |
| Ícone do app | `AlertaDevopsFahhhh.Frm/fahhh_icon.ico` (embutido no .exe) |
| Meme + som | `AlertaDevopsFahhhh.Frm/Media/` |

**Quer forçar logout sem abrir o app?** Deleta o `msal.cache` e pronto, amnésia total.

## Estrutura do código

```
AlertaDevopsFahhhh.Frm/
├── Program.cs                       # Entry point, onde tudo começa
├── Form1.cs / Form1.Designer.cs     # Tela principal — botões, timer, checks
├── NotificationForm.cs              # O FAHHHH em forma de janela
├── Services/
│   ├── IAuthProvider.cs             # InteractiveAuthProvider (MSAL)
│   ├── DevOpsClient.cs              # REST client (orgs/projects/teams/boards/members/areas + WIQL + batch)
│   └── AppSettings.cs               # Persistência JSON em APPDATA
├── Media/
│   ├── fahhh-meme-fahhhh.png        # O meme
│   └── fahhhhhhhhhhhhhh.mp3         # O som
└── fahhh_icon.ico                   # O ícone
```

## Quando as coisas dão FAHHHH (troubleshooting)

**"Login falhou"**  
Conta sem acesso à org? Browser bloqueando cookies de `login.microsoftonline.com`? Tenta denovo. Se sua empresa tem política de conditional access maluca, aí já é conversa com o TI.

**Fez login mas nenhuma org apareceu**  
Sua conta pode estar em outro tenant que o `organizations` authority não cobre. Raro. Se for esse o caso, cria uma issue e a gente troca por `common`.

**WIQL reclamando de auth mesmo logado**  
Token pode ter escorregado. Logout → Login de novo e resolve.

**500 no `workitemsbatch`**  
O endpoint é limitado a 200 IDs por chamada. A gente já chunka, então só deve acontecer se sua coluna tem MILHARES de cards (tipo "Concluído" num projeto de 5 anos). A primeira rodada vai demorar um pouco. As próximas são rápidas porque só o delta importa.

**Som não toca**  
`Media/fahhhhhhhhhhhhhh.mp3` não foi pro output. Build de novo. Fallback automático é `SystemSounds.Exclamation` (aquele "ting" triste do Windows, bem menos dramático).

**Popup sem meme**  
Mesmo drama, mas com a PNG. Rebuild resolve.

**"Mas e se eu monitorar 'Concluído' e cada card concluído me alertar?"**  
Vai virar FAHHHH em loop. Não faça isso com você.

---

Feito com raiva de PR esquecido. 🌪️
