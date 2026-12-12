<p align="center">
  <img src="docs/icone.png" alt="Ícone do Órbita" width="96">
</p>

# Órbita

Controle o mouse, os vídeos e o teclado do Windows com um joystick. O Órbita usa XInput para ler os comandos.

![Tela de perfis do Órbita](docs/perfis.png)

Perfis para Desktop, YouTube e Twitch vêm prontos para personalização. Você pode criar perfis, atribuir ações aos botões, montar macros e alternar para o Modo Jogo pelo controle.

## Instalação

1. Baixe `Orbita-win-x64.zip` na [página de versões](../../releases/latest).
2. Extraia todo o conteúdo do ZIP em uma pasta de sua escolha.
3. Abra **Orbita.exe**. O pacote inclui o ambiente .NET necessário.

O aplicativo foi desenvolvido para Windows 11 x64 e controles compatíveis com XInput. A compatibilidade de cada modelo depende do modo de conexão e deve ser verificada na aba Diagnóstico.

## Primeiro uso

1. Abra **Orbita.exe**. Se estiver usando o ZIP, extraia o pacote completo antes de abrir. Mantenha todos os arquivos da pasta juntos.
2. Conecte um controle compatível com XInput. Abra **Diagnóstico** e mova os analógicos. Em caso de múltiplos dispositivos, selecione a porta que responde aos comandos.
3. Abra **Perfis**. A lista suspensa escolhe o perfil que será editado. Use **Ativar** para aplicá-lo ou troque de perfil diretamente pelo menu radial.
4. Fechar a janela mantém o aplicativo junto ao relógio. Dê dois cliques no ícone para reabrir. Use o menu do ícone ou **Sair do aplicativo** para encerrar.

Para pausar todos os comandos do controle no PC, clique em **Pausar / retomar** na janela ou use a opção do ícone junto ao relógio. Use a mesma opção para voltar.

A opção **Iniciar com o Windows** em **Ajustes** é voluntária. Para desinstalar, desmarque a opção, salve, saia do aplicativo e remova a pasta do pacote. As configurações pessoais ficam separadas.

## Comandos iniciais

| Entrada | Ação |
|---|---|
| Analógico esquerdo | Mover o ponteiro. Incline pouco para movimentos finos. |
| RT e LT | Cliques esquerdo e direito. Mantenha RT pressionado para arrastar. |
| Analógico direito | Rolar a página. A velocidade varia com a inclinação. |
| Direcional ↑ ou ↓ | Volume geral do Windows. |
| Direcional ← ou → | Voltar ou avançar no navegador no Desktop. Nos perfis de vídeo, navegar no tempo quando disponível. |
| A | Enter no Desktop. Pausar ou retomar a mídia nos perfis de vídeo. |
| B | Esc no perfil ativo. Fechar o teclado durante a digitação. |
| X | Clique duplo no Desktop. Tela cheia no vídeo. |
| Y | Nova aba no Desktop, legendas no YouTube e modo teatro na Twitch. |
| LB e RB | Aba anterior e próxima aba. |
| L3 e R3 | Separadamente, silenciar o volume e clicar com o botão central. |
| BACK | Segure, aponte o analógico direito e solte BACK com o analógico inclinado. Volte ao centro antes de soltar para cancelar. |
| START | Abrir ou fechar o teclado flutuante. |

Aguarde o controle voltar ao repouso ao entrar ou sair de um modo. Se houver movimento involuntário, aumente a zona morta em **Ajustes**. O controle físico continua disponível aos demais programas. Se outro remapeador também estiver ativo, os comandos podem aparecer duas vezes.

## Modo Jogo

Selecione **Modo Jogo** no menu radial antes de jogar. O aplicativo suspende seus comandos do PC, inclusive START e BACK. Para voltar, pressione os dois analógicos como botões, L3 e R3, por pelo menos dois segundos e solte ambos. O jogo também pode responder a essa combinação. O atalho pode ser alterado em **Ajustes**. Também é possível voltar pelo ícone junto ao relógio.

## Teclado virtual

Selecione o campo com RT e aperte START. Use o direcional e A ou aponte o analógico esquerdo e clique com RT nas teclas. Alterne entre os métodos na mesma palavra. X apaga, Y insere espaço, LB alterna maiúsculas e RB mostra números e símbolos. O texto é inserido à medida que você digita. B e START fecham sem enviar e mantêm o texto no campo. **Enter** confirma e pode publicar uma mensagem no chat.

## YouTube e Twitch

Selecione o perfil do site e dê foco ao vídeo. Os atalhos de tempo e tela cheia dependem do reprodutor. Se a busca ou o chat estiverem ativos, volte ao vídeo. Os comandos locais fazem uma verificação da janela ativa, do título e do campo de edição. Essa verificação pode variar com o navegador. Em lives, a plataforma pode não oferecer retrocesso. A pausa global atua sobre a mídia escolhida pelo Windows, que pode ser outra aba ou uma música.

O aplicativo opera com as permissões normais da sua conta. Não espere controle sobre a tela de segurança do Windows ou programas com privilégios mais altos.

## Personalização

Clique no desenho ou na lista de botões para definir toque, toque duplo e pressão longa. Se cadastrar toque duplo, a ação simples espera o intervalo de reconhecimento. Se cadastrar pressão longa, a ação de toque pode acontecer apenas ao soltar. Para arrastar sem atraso, deixe RT com apenas o clique esquerdo. BACK e START ficam reservados para navegação. Os dois analógicos aceitam ponteiro, rolagem, volume ou desligado.

O menu comporta até 11 perfis e o Modo Jogo. Para criar outro, selecione um dos três conjuntos de comandos como base. Em **Editar perfil**, mudar o reprodutor de referência mantém seus atalhos. Exemplos de teclas aceitas incluem Ctrl+Shift+Tab, Alt+Left, Enter e F11.

## Macros e privacidade

1. Em **Macros**, clique em **Nova macro**. Nomeie, adicione ações ou clique em **Gravar**. Selecione um programa, endereço, atalho, texto ou pausa em milissegundos.
2. Para gravar, prepare a janela de destino atrás do Órbita. Uma camada translúcida recebe seus cliques, rolagem e atalhos. Ela permite demonstrar os passos sem executar esses comandos na janela de fundo. A gravação não acompanha mudanças de tela de outros aplicativos. Para sequências que mudam de janela, combine etapas de gravação com o editor.
3. A opção de incluir texto inicia desligada a cada sessão. Não grave senhas nem dados privados. O texto incluído fica legível no arquivo local e na cópia de recuperação. F9 conclui. Esc ou perda de foco descarta a demonstração.
4. Revise as ações, altere os intervalos e salve. Os cliques usam posições absolutas em pixels. A janela deve estar no mesmo lugar ao reproduzir. O carregamento dos sites pode variar.
5. Em **Perfis**, clique no botão desejado, escolha **Executar macro** e selecione a sequência. **Testar** na lista de macros executa ações reais após três segundos. Confira a janela de destino antes de testar.

Para interromper a execução use **Ctrl + Alt + F8** ou **Interromper macro** no menu do ícone. Se o atalho já estiver em uso, utilize o ícone. Ao desconectar o controle, o aplicativo interrompe as macros e solta os cliques mantidos por ele.

## Arquivos e compilação

Os perfis e as macros ficam em `%LOCALAPPDATA%\OrbitaX05\perfis.json`. A versão anterior fica em `perfis.json.bak`. Para fazer uma cópia, encerre o aplicativo e copie os arquivos. O programa não exige conta nem sincroniza esses dados.

Para desenvolver, instale o SDK .NET 10 x64 e execute o comando abaixo no PowerShell. No computador usado para desenvolver o projeto, o script reconhece o SDK em `M:\ControleX05\sdk` e coloca nesse disco os caches e arquivos de compilação. Em outras máquinas, usa o SDK disponível no PATH e grava a saída em `%LOCALAPPDATA%\OrbitaBuild`.

```powershell
.\Compilar.ps1 -Testar -Publicar
```

O parâmetro opcional `-Raiz` define a pasta dos arquivos de compilação. O script procura um SDK em `sdk\dotnet.exe` dentro dessa pasta e, se ele não existir, usa o SDK disponível no PATH. O primeiro uso pode precisar baixar pacotes da Microsoft. O relatório e as prévias ficam na subpasta `testes` da raiz escolhida.

## Limites dos testes

A suíte valida a máquina de estados com leituras simuladas, verifica o XInput disponível, abre janelas sem ativá-las, renderiza telas e testa o armazenamento em diretórios isolados. O comportamento dos botões físicos, a perda de conexão real, o foco em tela cheia, as combinações de reprodutores, os cliques posicionais e a inicialização após novo login exigem confirmação no uso real.
