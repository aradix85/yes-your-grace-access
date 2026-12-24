using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class SentencesTests
    {
        [Theory]
        [InlineData("A letter", "Your Majesty,\n\nThe well is dry. We need water! Will you help us?\r\nYour people", "Your Majesty,|The well is dry.|We need water!|Will you help us?|Your people")]
        [InlineData("No full stop", "The well is dry", "The well is dry")]
        [InlineData("A space at the end", "The well is dry. ", "The well is dry.")]
        [InlineData("An abbreviation", "Ask Mr. Miller. He knows Mr.", "Ask Mr. Miller.|He knows Mr.")]
        [InlineData("An abbreviation at the end of a line", "Ask Mr.\nHe knows.", "Ask Mr.|He knows.")]
        [InlineData("A hesitation", "I... I do not know… Perhaps. No.", "I... I do not know… Perhaps.|No.")]
        [InlineData("A question that trails off", "The well...? Dry.", "The well...?|Dry.")]
        [InlineData("Several marks", "What?! Dry!! No.", "What?!|Dry!!|No.")]
        [InlineData("A mark in the middle", "\"Dry!\" she said. It cost 1.5 gold.", "\"Dry!\" she said.|It cost 1.5 gold.")]
        [InlineData("Quotes and brackets that close", "She said: \"Dry.\" (It was.) True.", "She said: \"Dry.\"|(It was.)|True.")]
        [InlineData("Spanish", "¡Agua! ¿Dónde? Aquí.", "¡Agua!|¿Dónde?|Aquí.")]
        [InlineData("Without spaces", "井戸が涸れた。「水を！」助けて", "井戸が涸れた。|「水を！」|助けて")]
        [InlineData("Without spaces, several marks", "水！？ない。", "水！？|ない。")]
        [InlineData("Dashes for a name under a letter", "Nobody is coming.\n\n---", "Nobody is coming. ---")]
        [InlineData("Only dots", "...", "...")]
        [InlineData("Nothing", "", "")]
        public void A_text_is_cut_into_its_sentences(string what, string text, string sentences)
        {
            Assert.True(sentences == string.Join("|", Sentences.Cut(text, new[] { "Mr." })), what);
        }

        [Theory]
        [InlineData("MAP|Grevno, castle", "MAP. Grevno, castle")]
        [InlineData("Dear king,|Help!|Yours|(all of us)|Continue", "Dear king, Help! Yours. (all of us). Continue")]
        [InlineData("\"Help!\"|「水。」|Wait…|100%|Go", "\"Help!\" 「水。」 Wait… 100%. Go")]
        [InlineData("|Throne|", "Throne")]
        [InlineData("", "")]
        public void Texts_are_joined_to_one_that_pauses_between_them(string texts, string joined)
        {
            Assert.Equal(joined, Sentences.Join(texts.Split('|')));
        }
    }
}
