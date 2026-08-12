# Macro Pad v3 Server

Esta solução contém o slice server-centric do Macro Pad v3. O código legado em
`code/server` não participa desta solução.

Execute os comandos a partir deste diretório:

```bash
dotnet restore MacroPad.sln
dotnet build MacroPad.sln
dotnet test MacroPad.sln
```

Os projetos de produção estão em `src/`; os testes de unidade, integração e
arquitetura estão em `tests/`.
