# Gestão de Oficina

[![CI](https://github.com/abnerbolandim/gestao-oficina/actions/workflows/ci.yml/badge.svg)](https://github.com/abnerbolandim/gestao-oficina/actions/workflows/ci.yml)
[![Kubernetes](https://github.com/abnerbolandim/gestao-oficina/actions/workflows/kubernetes.yml/badge.svg)](https://github.com/abnerbolandim/gestao-oficina/actions/workflows/kubernetes.yml)

Sistema para uma oficina mecânica fictícia, a **Oficina Modelo**. O atendente cadastra clientes, veículos e peças e abre a ordem de serviço. O mecânico lança serviços e peças e conclui a OS. Na hora em que a OS é concluída, o cliente recebe por e-mail o recibo em PDF.

## Veja no ar

**https://gestao-oficina-gules.vercel.app**

| Perfil | E-mail | Senha |
| --- | --- | --- |
| Atendente | `atendente@oficina.dev` | `Oficina@123` |
| Mecânico | `mecanico@oficina.dev` | `Oficina@123` |

- O primeiro acesso pode levar até 1 minuto: a API e o serviço Java ficam no plano grátis do Render, que desliga depois de 15 minutos sem uso.
- Pode mexer à vontade. Sempre que a API religa, os dados voltam para os da oficina de exemplo.
- Os recibos vão para uma caixa de e-mail de teste e nunca saem para um endereço de verdade.
- Onde cada parte roda: painel na Vercel, API e serviço Java no Render, PostgreSQL no Neon e RabbitMQ no CloudAMQP, todos no plano grátis.

São três aplicações conversando entre si:

- **API em C# (.NET 10)** com as regras do negócio
- **Serviço em Java (Spring Boot)** que gera o PDF e manda o e-mail
- **Painel em React + TypeScript** usado pela oficina

Tudo sobe com um comando no Docker Compose e também roda no Kubernetes. O GitHub Actions testa as três a cada push, roda os testes no navegador e sobe a oficina inteira num cluster kind para conferir o fluxo de ponta a ponta.

O painel abre num resumo do mês: faturamento, ticket médio, faturamento por semana, carros esperando e peças acabando.

![Resumo da oficina com números do mês e gráfico por semana](docs/screenshots/resumo.png)

| Ordens de serviço | Uma OS por dentro |
| --- | --- |
| ![Lista de ordens de serviço](docs/screenshots/ordens.png) | ![Detalhe de uma OS com serviços, peças e total](docs/screenshots/ordem.png) |

![Lista de peças com aviso de estoque baixo](docs/screenshots/pecas.png)

A agenda mostra os carros marcados na semana. O horário vai de meia em meia hora (seg. a sex. das 8h às 17h, sáb. até 12h), cabem 2 carros por horário, e quando o carro chega a atendente transforma o agendamento em OS com um clique.

![Agenda da semana com os carros marcados por dia](docs/screenshots/agenda.png)

Cada carro tem o seu histórico: quantas vezes veio, quanto já gastou e o que foi feito em cada OS.

![Histórico de um carro com as OS, serviços e peças de cada visita](docs/screenshots/historico.png)

O recibo que chega para o cliente (visto no Mailpit):

![E-mail com o recibo em PDF anexado](docs/screenshots/recibo-email.png)

## Rastreando um pedido de ponta a ponta

A API e o serviço Java mandam rastreamentos, métricas e logs com OpenTelemetry para o Aspire Dashboard. O identificador do rastreamento viaja junto com a mensagem no RabbitMQ, então concluir uma OS aparece como uma história só: a requisição na API, as consultas no banco, o envio para a fila e o serviço Java recebendo.

![Rastreamento de uma OS concluída passando pela API, banco, RabbitMQ e serviço Java](docs/screenshots/rastreamento.png)

## Como funciona

```mermaid
flowchart LR
    painel[Painel React] -->|/api| api[API .NET]
    api --> db[(PostgreSQL)]
    api -->|evento: OS concluída| rabbit[[RabbitMQ]]
    rabbit --> java[Serviço Java]
    java -->|PDF + e-mail| mail[Mailpit]
```

1. O mecânico conclui a OS no painel.
2. A API salva a OS e, **na mesma transação**, grava o evento numa tabela `outbox_messages`.
3. Um processo em segundo plano da API lê essa tabela e publica o evento no RabbitMQ.
4. O serviço Java recebe o evento, gera o PDF e envia o e-mail.

Se o RabbitMQ ou o serviço Java estiverem fora do ar, nada se perde: o evento espera na tabela ou na fila e é entregue quando eles voltam.

Se duas pessoas mexem na mesma OS ou na mesma peça ao mesmo tempo, quem salvar por último recebe um aviso para recarregar, em vez de passar por cima do que o outro fez. Isso usa a coluna `xmin` do PostgreSQL como número de versão (controle de concorrência otimista). Assim uma OS nunca é concluída duas vezes nem gera dois recibos.

## Tela ao vivo

Quando alguém muda alguma coisa, as outras telas abertas se atualizam sozinhas, sem apertar F5. Se o mecânico conclui uma OS no celular, a lista no computador do balcão já mostra "Concluída".

1. Depois que o banco confirma a gravação, a API anota o que mudou (OS, peças, clientes, veículos ou agenda).
2. Ela publica esse aviso numa exchange do RabbitMQ que entrega uma cópia para cada réplica da API. Assim, com 2 réplicas no Kubernetes, todo mundo ouve tudo.
3. Cada réplica repassa o aviso aos navegadores conectados por WebSocket, com SignalR.
4. O painel recarrega só o que está na tela, pelo caminho normal e com login. O aviso não leva dados, só o nome do que mudou.

No menu, a bolinha verde "Ao vivo" mostra que a conexão está de pé. Se ela cair, o painel tenta de novo sozinho e recarrega a tela quando volta.

## Quem fez o quê

Cada OS guarda um histórico que ninguém consegue editar nem apagar pelo sistema: quem abriu, quem começou, cada serviço e peça lançados, quem concluiu ou cancelou, com data e hora. Ele aparece no fim da tela da OS.

O registro é gravado na mesma operação que a mudança. Se a mudança falhar, nada é registrado; se der certo, o registro existe com certeza. O nome vem do token de quem está logado, e não do que o navegador manda.

## Tecnologias

**API** (`src/`)
- .NET 10, ASP.NET Core, Entity Framework Core com PostgreSQL
- Login com JWT e dois perfis (atendente e mecânico), cada um com suas permissões
- Limite de 5 tentativas de login por minuto por visitante
- Erros no padrão ProblemDetails, com mensagens em português
- Outbox Pattern para publicar eventos no RabbitMQ sem perder nenhum
- SignalR para avisar os navegadores em tempo real, com RabbitMQ ligando as réplicas
- Documentação interativa da API com Scalar em `/docs` (em desenvolvimento)

**Serviço de recibos** (`services/notifications/`)
- Java 25, Spring Boot 4, Spring AMQP
- PDF com OpenPDF e e-mail com Spring Mail
- Tenta 3 vezes; se continuar falhando, a mensagem vai para uma fila de erro (DLQ)
- Não manda o mesmo recibo duas vezes se a mensagem chegar repetida

**Painel** (`web/`)
- React 19, TypeScript, Vite
- React Router e TanStack Query
- Atualização ao vivo com o cliente SignalR
- Cada perfil vê só os botões que pode usar
- Funciona no celular

**Infraestrutura**
- Docker e Docker Compose
- OpenTelemetry com Aspire Dashboard; a API escreve logs em JSON
- Kubernetes com Kustomize (`k8s/`)
- GitHub Actions: testes, build e publicação das imagens no GitHub Container Registry

## Segurança

A demo é pública e a senha está aqui no README, então o projeto foi pensado para receber visita de qualquer pessoa.

**Login e permissões**
- Toda rota da API exige login, menos o próprio login e o health check. Uma rota nova já nasce fechada, porque a regra padrão é "precisa estar logado".
- As senhas ficam guardadas com hash (ASP.NET Core Identity). No ar, o token JWT é assinado com uma chave que só existe no servidor, e a API só aceita a assinatura HS256 (um token assinado de outro jeito é recusado).
- Cada mudança numa OS fica registrada com o nome de quem fez (veja "Quem fez o quê").
- Um login errado sempre responde "E-mail ou senha incorretos" e leva o mesmo tempo, exista o e-mail ou não. Assim não dá para descobrir quais e-mails têm conta.
- No máximo 5 tentativas de login por minuto para cada visitante, contadas pelo endereço real dele (e não pelo da Vercel, que é o mesmo para todos). Assim, quem erra a senha de propósito não tranca o login dos outros. Somando todo mundo, são no máximo 60 logins por minuto.

**Contra abuso**
- Cada pessoa pode fazer até 300 requisições por minuto, e cada conta até 1.200 no total. Passou disso, a API responde 429 com uma mensagem clara.
- O corpo de uma requisição pode ter no máximo 64 KB, e a tela ao vivo aceita no máximo 500 conexões ao mesmo tempo.
- Números absurdos não quebram nada: a quantidade vai até 10.000 por vez, o estoque até 100.000 unidades, uma OS até 50 serviços e 50 peças, e a página da lista até 10.000.
- Na agenda, só vale agendar até 90 dias à frente, e datas fora de 2000 a 2100 recebem uma mensagem clara em vez de um erro.
- Na demonstração no ar, cada tabela (clientes, veículos, peças, OS e agendamentos) aceita no máximo 500 cadastros, para ninguém lotar o banco gratuito. Editar continua liberado, e o limite volta a zero quando o servidor reinicia e a demonstração é limpa.
- Nomes, descrições e e-mails não aceitam palavrões nem abreviações ofensivas (fdp, vsf e companhia), mesmo disfarçados com acento, números no lugar de letras, letras repetidas ou separadas por ponto. A comparação é por palavra inteira, então sobrenomes como Pinto e Cunha passam normalmente.
- Caracteres invisíveis de controle (como o nulo) são recusados com uma mensagem clara, e o código da peça aceita só letras, números, hífen e ponto.
- Na busca, `%` e `_` contam como letra comum, e não como curinga do SQL.

**Na rede**
- O painel e a API mandam cabeçalhos de segurança: Content-Security-Policy, X-Frame-Options, nosniff, Referrer-Policy e os de isolamento (Cross-Origin-Opener, Embedder e Resource Policy). As respostas da API não ficam guardadas em cache.
- No ar, a API só conversa com o PostgreSQL depois de conferir o certificado do servidor, e a fila e o e-mail usam TLS obrigatório.

**Nos containers**
- No Docker Compose e no Kubernetes, a API, o painel e o serviço Java rodam sem root, com o disco só de leitura e sem as permissões extras do Linux.
- No Docker Compose, as portas abrem só para o próprio computador (`127.0.0.1`), e não para a rede.

**Dados da demo**
- Toda vez que a API liga no ar, os dados voltam para os da oficina de exemplo, numa transação só. Os logins continuam.
- Os recibos vão para uma caixa de e-mail de teste e nunca para um endereço de verdade.

**No repositório**
- Nenhuma senha de produção no código. Elas ficam nas variáveis de ambiente da hospedagem.
- O CodeQL procura falhas de segurança no C#, no TypeScript, no Java e nos workflows a cada push.
- O Dependabot abre um pedido de atualização toda semana quando sai versão nova de algum pacote.
- O OWASP ZAP ataca o sistema no CI, com ele rodando de verdade: confere as páginas do painel e testa cada rota da API (com login) contra injeção de SQL, XSS e outros ataques comuns. Qualquer aviso novo deixa o CI vermelho. O script fica em `security/zap-scan.sh` e as decisões sobre os alertas em `security/zap-rules.tsv`.
- O Gitleaks procura senhas e chaves esquecidas em todos os commits do histórico, a cada push. Se achar alguma, o CI fica vermelho e as imagens não são publicadas.
- O Trivy confere as imagens Docker no CI. Se alguma tiver falha alta ou crítica que já tenha correção, ela não é publicada.
- As GitHub Actions de terceiros ficam presas pelo hash do commit, para ninguém trocar o código delas por baixo dos panos.

## Rodando com Docker

Precisa só do Docker.

```sh
docker compose up -d --build
```

| O quê | Onde |
| --- | --- |
| Painel | http://localhost:8080 |
| E-mails enviados (Mailpit) | http://localhost:8025 |
| Filas (RabbitMQ) | http://localhost:15672 (usuário `oficina`, senha `oficina`) |
| Rastreamentos, métricas e logs (Aspire Dashboard) | http://localhost:18888 |

Na primeira vez, o sistema já sobe com uma oficina de exemplo: 10 clientes, 12 carros, 12 peças (algumas acabando), 34 ordens de serviço em todas as situações, espalhadas pelas últimas 8 semanas, e 8 carros agendados para os próximos dias. Assim dá para sair clicando sem cadastrar nada.

Na tela de login há dois botões para entrar com as contas de demonstração:

| Perfil | E-mail | Senha |
| --- | --- | --- |
| Atendente | `atendente@oficina.dev` | `Oficina@123` |
| Mecânico | `mecanico@oficina.dev` | `Oficina@123` |

## Rodando no Kubernetes

Com um cluster local (Docker Desktop, kind ou minikube), não precisa compilar nada: o Kubernetes baixa as imagens que o GitHub Actions publica no GitHub Container Registry.

```sh
kubectl apply -k k8s
kubectl -n oficina port-forward svc/web 8090:8080
```

Para testar uma mudança no código antes de publicar, use as imagens feitas na sua máquina:

```sh
docker compose build
docker tag gestao-oficina-api:latest gestao-oficina-api:local
docker tag gestao-oficina-web:latest gestao-oficina-web:local
docker tag gestao-oficina-notifications:latest gestao-oficina-notifications:local

kubectl apply -k k8s/local
```

O painel fica em http://localhost:8090. A API e o painel rodam com 2 réplicas cada, e todos os serviços têm health checks. Para conferir o fluxo inteiro, existe o `k8s/smoke-test.sh`: ele abre uma OS, conclui e espera o recibo chegar no Mailpit. É o mesmo teste que o GitHub Actions roda no cluster kind.

## Desenvolvendo

Precisa do .NET 10, do Node.js 24 e do Docker.

```sh
docker compose up -d db rabbitmq mailpit notifications

dotnet run --project src/Oficina.Api --launch-profile http

cd web
npm install
npm run dev
```

O painel abre em http://localhost:5173 e a documentação da API em http://localhost:5080/docs.

## Testes

```sh
dotnet test

cd web
npm test
npm run lint

docker build services/notifications
```

- **API e domínio:** 167 testes. Os de integração sobem um PostgreSQL e um RabbitMQ de verdade com Testcontainers.
- **Painel:** 68 testes com Vitest e Testing Library.
- **Serviço Java:** 14 testes, que rodam dentro do build da imagem.
- **No navegador:** Playwright abre o Chrome com a oficina rodando no Docker Compose. A atendente cadastra cliente, carro e peça e abre a OS, o mecânico lança o serviço e conclui, e o teste espera o recibo chegar no Mailpit. Outro teste abre duas janelas, uma da atendente e uma do mecânico, e confere que o cliente novo aparece na tela do mecânico sem recarregar. Para rodar: `docker compose up -d --build` e depois `npm run e2e` dentro de `web`.

## Pastas

```
src/
├── Oficina.Domain/          regras do negócio (OS, peças, clientes, veículos)
├── Oficina.Infrastructure/  banco, migrações, outbox e RabbitMQ
└── Oficina.Api/             controllers, login e tratamento de erros
tests/                       testes de domínio e de integração da API
services/notifications/      serviço Java de recibos
web/                         painel React
k8s/                         Kubernetes: base/ com os manifestos, local/ para imagens da máquina, smoke test
.github/workflows/           CI e teste no Kubernetes
```
