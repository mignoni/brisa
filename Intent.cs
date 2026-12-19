using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;

// Lightweight local nearest-neighbour classifier. A match can only change observation order.
static class Intent {
    static readonly string[] examples=[
        "entre na seção", "mostre a lista", "vá até o formulário", "mude para a guia", "navegue pelo menu",
        "abra os detalhes", "escolha a opção", "filtre os resultados", "encontre o link", "acesse a aba",
        "qual a cor", "descreva a foto", "analise o gráfico", "o que aparece na imagem", "veja o desenho"
    ];
    static HashSet<string> Tokens(string words)=>Regex.Matches(words.ToLowerInvariant(),@"\p{L}{3,}")
        .Select(m=>m.Value).Take(50).ToHashSet();
    static readonly HashSet<string>[] training=examples.Select(Tokens).ToArray();
    internal static bool ControlsFirst(string request) {
        var input=Tokens(request);
        if(input.Count==0) return false;
        double best=0;
        bool result=false;
        for(int i=0;i<training.Length;i++) {
            var sample=training[i];
            double score=sample.Count(input.Contains)/Math.Sqrt(sample.Count*input.Count);
            if(score>best) { best=score; result=i<10; }
        }
        return result && best>=0.52;
    }
}
