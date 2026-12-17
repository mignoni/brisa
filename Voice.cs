using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

static class Voice {
    internal enum Command { None, Speak, Silent, Continuous, Once, Stop, Clear }
    // Match the entire user utterance, never a phrase embedded in a dictation.
    internal static Command Setting(string words) {
        string text=words.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        text=Regex.Replace(text,@"\p{Mn}","");
        text=Regex.Replace(text,@"[^a-z0-9]+"," ").Trim();
        text=Regex.Replace(text,@"^(?:(?:brisa|por favor|pode|voce pode|eu quero que voce) )+| (?:por favor|brisa)$","");
        if(Regex.IsMatch(text,@"^(pare de|para de|deixe de|nao quero mais que voce|nao precisa mais) (falar|ler|dizer|narrar|fale|leia) (as )?respostas( em voz alta)?$") ||
           Regex.IsMatch(text,@"^(nao (fale|leia)( mais)? (as )?respostas|responda (so|apenas) (por|em) texto|pare de falar|fique em silencio)$"))
            return Command.Silent;
        if(Regex.IsMatch(text,@"^((volte a |comece a |pode voltar a )?(falar|ler|dizer|narrar)|fale|leia|volte a ler|volte a falar|voltar a falar) (as )?respostas( em voz alta)?$") ||
           text=="volte a falar" || text=="responda em voz alta") return Command.Speak;
        var option=Regex.Match(text,@"^(ative|ativa|ativar|ligue|liga|ligar|habilite|habilitar|marque|desative|desativa|desativar|desligue|desliga|desligar|desabilite|desabilitar|desmarque) (?:(?:a |o |as )?(?:opcao )?)(voz continua|escuta continua|falar respostas|falar as respostas|leitura das respostas|respostas faladas|respostas por voz)$");
        if(option.Success) {
            bool on=!option.Groups[1].Value.StartsWith("des");
            if(option.Groups[2].Value.EndsWith("continua")) return on?Command.Continuous:Command.Once;
            return on?Command.Speak:Command.Silent;
        }
        if(Regex.IsMatch(text,@"^(encerrar conversa|encerrar a conversa|desligar microfone|desligue o microfone|pare de ouvir|pausar|pause|pausar escuta|parar de ouvir)$")) return Command.Stop;
        if(text=="nova conversa" || text=="inicie uma nova conversa" || text=="limpar conversa") return Command.Clear;
        return Command.None;
    }
    public static bool StopWord(string words) {
        switch(words.Trim().TrimEnd('!', '.', '?', ',').ToLowerInvariant()) {
            case "pare": case "parar": case "cancela": case "cancelar": case "para": case "pare agora": case "pode parar": return true;
            default: return false;
        }
    }
}
