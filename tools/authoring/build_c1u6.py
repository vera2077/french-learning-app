import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from unit_builder import build
from make_lesson import vocab as V, lesson

U="c1-u6"
def G(t,e,*xs): return dict(title=t, explanation=e, examples=list(xs))

def nc(cs):
    out=[]
    for c in cs:
        if len(c)==5:
            out.append(dict(prompt=c[0], options=list(c[1:]), answer=c[1], explanation="The passage supports this answer.", skill="Meaning"))
        else:
            p,o,a,x=c
            out.append(dict(prompt=p, options=list(o), answer=a, explanation=x, skill="Meaning"))
    return out

def mk(n,title,topic,vocab,grammar,sf,se,fill_prompt,fill_fr,*rest,reading=None,checks=None,dialogue=None,extra=None,input_mode="Reading",input_fr=None,input_en=None,input_checks=None,input_mediation="Explain the central idea to a partner."):
    if rest and isinstance(rest[0], list):
        opts=list(rest[0]); ans=rest[1]; exp=rest[2]; wp=rest[3]; wc=rest[4]
    else:
        opts=list(rest[:4]); ans=rest[4]; exp=rest[5]; wp=rest[6]; wc=rest[7]
    ex=dict(
        focus_fr=vocab[0][0], focus_options=[vocab[i][1] for i in range(4)],
        focus_answer=vocab[0][1], focus_explanation="Match the French word with its English meaning.",
        listen_options=[sf,vocab[1][3],vocab[2][3],vocab[3][3]],
        listen_explanation="Listen for the words used in the sentence.",
        fill_prompt=fill_prompt, fill_fr=fill_fr, fill_options=opts, fill_answer=ans, fill_explanation=exp,
        word_order=dict(prompt="Put the words in order.", answer=sf, explanation="Keep the narrative order clear."),
        translation=dict(prompt="Translate this French sentence into English.", fr=sf, en=se, acceptable=[se], explanation="Translate the meaning, not word for word."),
        dictation=sf, dictation_explanation=se,
        writing=dict(prompt=wp, checklist=wc, answer=sf, explanation="Use the lesson language and check your register."),
        reading_checks=nc(checks) if checks else [])
    if dialogue: ex["dialogue_completion"]=dialogue["completion"]
    inp=dict(title=title+" input", mode=input_mode, fr=input_fr or sf, en=input_en or se, checks=nc(input_checks) if input_checks else [], mediation=input_mediation)
    return lesson(title=title, topic=topic,
        summary=f"Interpret and produce C1 language about {topic.lower()}.",
        objectives=["Understand a personal narrative about identity.","Use precise memory and narrative language.","Produce a coherent memoir or interview response."],
        grammar=grammar, objective_fr="Comprendre un récit personnel et repérer le point de vue.",
        objective="Understand a personal narrative and identify its point of view.",
        warmup_fr="Quel souvenir vous revient d'abord ?", warmup="Which memory comes back first?",
        example_fr=sf, example=se,
        listening_fr=sf, listening=se,
        practice_fr="Reformulez le souvenir en une phrase au passé.",
        practice="Reformulate the memory in one past-tense sentence.",
        prompt_fr="À l'oral, racontez ce souvenir en gardant un point de vue clair.",
        prompt="Orally tell this memory while keeping a clear point of view.",
        recap_fr="Aujourd'hui : identité, mémoire et voix narrative.",
        recap="Today: identity, memory and narrative voice.",
        section_objective="Build control of memory and narrative language.",
        vocab=vocab, input=inp, extra_speaking=extra, dialogue=dialogue["block"] if dialogue else None,
        reading=reading, **ex)

L1=[
V("identité","identity","f","L'identité se construit aussi par le récit.","Identity is also built through narrative."),
V("appartenance","belonging","f","Le sentiment d'appartenance est complexe.","The feeling of belonging is complex."),
V("mémoire","memory","f","La mémoire familiale se transmet.","Family memory is passed on."),
V("souvenir","memory; souvenir","m","Un souvenir peut être collectif.","A memory can be collective."),
V("origine","origin","f","Elle revendique ses origines.","She claims her origins."),
V("racine","root","f","Les racines ne sont pas fixes.","Roots are not fixed."),
V("récit","narrative","m","Le récit personnel interroge l'identité.","Personal narrative questions identity."),
V("transmission","transmission","f","La transmission passe par les histoires.","Transmission happens through stories."),
V("héritage","heritage","m","Cet héritage est ambivalent.","This heritage is ambivalent."),
V("communauté","community","f","La communauté n'est pas uniforme.","The community is not uniform."),
V("se sentir","to feel","None","Je me sens à la fois ici et ailleurs.","I feel both here and elsewhere."),
V("se reconnaître","to recognise oneself","None","Elle se reconnaît dans ce récit.","She recognises herself in this narrative."),
V("revendiquer","to claim","None","Il revendique une double culture.","He claims a dual culture."),
V("transmettre","to pass on","None","Ma grand-mère m'a transmis cette histoire.","My grandmother passed this story on to me."),
V("à la fois","at once","None","Je suis à la fois française et algérienne.","I am both French and Algerian."),
V("ailleurs","elsewhere","None","Une partie de moi est ailleurs.","Part of me is elsewhere.")]
L2=[
V("enfance","childhood","f","Mon enfance a été bruyante.","My childhood was noisy."),
V("souvenir d'enfance","childhood memory","m","Ce souvenir d'enfance reste vif.","This childhood memory remains vivid."),
V("quartier","neighbourhood","m","Le quartier a beaucoup changé.","The neighbourhood has changed a lot."),
V("voisin","neighbour","m","Un voisin gardait les enfants.","A neighbour looked after the children."),
V("école","school","f","L'école était au bout de la rue.","The school was at the end of the street."),
V("été","summer","m","Nous passions l'été dehors.","We spent the summer outside."),
V("jouer","to play","None","Nous jouions dans la cour.","We used to play in the yard."),
V("grandir","to grow up","None","J'ai grandi entre deux langues.","I grew up between two languages."),
V("déménager","to move house","None","Ma famille a déménagé en 1998.","My family moved in 1998."),
V("se souvenir","to remember","None","Je me souviens de la cuisine.","I remember the kitchen."),
V("autrefois","formerly","None","Autrefois, la rue était calme.","Formerly, the street was quiet."),
V("soudain","suddenly","None","Soudain, tout a changé.","Suddenly, everything changed."),
V("souvent","often","None","Nous souvent rentrions tard.","We often came home late."),
V("chaque","each","None","Chaque été avait sa chanson.","Each summer had its song."),
V("pendant que","while","None","Pendant que ma mère cuisinait, je lisais.","While my mother cooked, I read."),
V("au bout de","at the end of","None","Au bout de la rue, il y avait un marché.","At the end of the street, there was a market.")]
L3=[
V("voix","voice","f","La voix narrative change tout.","The narrative voice changes everything."),
V("narrateur","narrator","m","Le narrateur est un enfant.","The narrator is a child."),
V("point de vue","point of view","m","Le point de vue reste intérieur.","The point of view remains internal."),
V("perspective","perspective","f","La perspective se déplace.","The perspective shifts."),
V("ton","tone","m","Le ton est tendre mais lucide.","The tone is tender but lucid."),
V("registre","register","m","Le registre familier crée l'intimité.","The informal register creates intimacy."),
V("ellipse","ellipsis","f","Une ellipse marque les années perdues.","An ellipsis marks the lost years."),
V("retour en arrière","flashback","m","Le retour en arrière explique la peur.","The flashback explains the fear."),
V("chronologie","chronology","f","La chronologie n'est pas linéaire.","The chronology is not linear."),
V("métaphore","metaphor","f","La métaphore de la maison revient.","The house metaphor returns."),
V("raconter","to tell","None","Elle raconte son départ.","She tells of her departure."),
V("évoquer","to evoke","None","Il évoque une odeur de pain.","He evokes the smell of bread."),
V("revenir","to return","None","Le souvenir revient sans prévenir.","The memory returns without warning."),
V("passer","to move on","None","Le temps passe trop vite.","Time passes too quickly."),
V("alors que","whereas","None","Alors que tout changeait, elle restait.","Whereas everything changed, she stayed."),
V("peu à peu","gradually","None","Peu à peu, la langue a disparu.","Gradually, the language disappeared.")]
L4=[
V("entretien","interview","m","L'entretien dure une heure.","The interview lasts an hour."),
V("témoignage","testimony","m","Son témoignage est bouleversant.","Her testimony is moving."),
V("question ouverte","open question","f","Une question ouverte invite au récit.","An open question invites narrative."),
V("relance","follow-up question","f","La relance précise un détail.","The follow-up clarifies a detail."),
V("silence","silence","m","Le silence fait partie de l'entretien.","Silence is part of the interview."),
V("écoute","listening","f","Une écoute attentive change le récit.","Attentive listening changes the narrative."),
V("confiance","trust","f","La confiance se construit lentement.","Trust is built slowly."),
V("anonymat","anonymity","m","L'anonymat protège la personne.","Anonymity protects the person."),
V("consentement","consent","m","Le consentement doit être explicite.","Consent must be explicit."),
V("archive","archive","f","L'archive conserve la voix.","The archive preserves the voice."),
V("interroger","to interview","None","Elle interroge sa mère.","She interviews her mother."),
V("reformuler","to rephrase","None","Je reformule pour vérifier.","I rephrase to check."),
V("préciser","to specify","None","Pouvez-vous préciser ce moment ?","Can you specify that moment?"),
V("évoquer","to mention","None","Il évoque son arrivée en France.","He mentions his arrival in France."),
V("d'après","according to","None","D'après elle, tout a commencé en hiver.","According to her, it all began in winter."),
V("au fil de","over the course of","None","Au fil de l'entretien, le récit se précise.","Over the interview, the narrative becomes clearer.")]
L5=[
V("mémoire collective","collective memory","f","La mémoire collective se transmet.","Collective memory is transmitted."),
V("commémoration","commemoration","f","La commémoration divise les familles.","The commemoration divides families."),
V("silence familial","family silence","m","Le silence familial pèse.","The family silence weighs heavily."),
V("secret","secret","m","Un secret structure le récit.","A secret structures the narrative."),
V("aveu","confession","m","L'aveu change la compréhension.","The confession changes understanding."),
V("deuil","grief","m","Le deuil n'est pas terminé.","The grief is not over."),
V("exil","exile","m","L'exil transforme les souvenirs.","Exile transforms memories."),
V("frontière","border","f","La frontière est aussi intérieure.","The border is also internal."),
V("langue maternelle","mother tongue","f","La langue maternelle revient dans les rêves.","The mother tongue returns in dreams."),
V("traduction","translation","f","La traduction ne résout pas tout.","Translation does not resolve everything."),
V("enfouir","to bury","None","La famille a enfoui ce souvenir.","The family buried this memory."),
V("ressurgir","to resurface","None","Le passé ressurgit.","The past resurfaces."),
V("transmettre","to hand down","None","Elle transmet la histoire à sa fille.","She hands the story down to her daughter."),
V("renouer","to reconnect","None","Il renoue avec sa langue.","He reconnects with his language."),
V("à travers","through","None","À travers ce récit, elle se reconstruit.","Through this narrative, she rebuilds herself."),
V("malgré","despite","None","Malgré le silence, elle écrit.","Despite the silence, she writes.")]
L6=[
V("bilan","assessment","m","Le bilan personnel est nuancé.","The personal assessment is nuanced."),
V("parcours","path","m","Son parcours est atypique.","Her path is atypical."),
V("tournant","turning point","m","Ce départ est un tournant.","This departure is a turning point."),
V("réconciliation","reconciliation","f","La réconciliation reste fragile.","Reconciliation remains fragile."),
V("transmission","transmission","f","La transmission continue.","The transmission continues."),
V("témoignage","testimony","m","Le témoignage devient un texte.","The testimony becomes a text."),
V("mémoire","memory","f","La mémoire est sélective.","Memory is selective."),
V("identité","identity","f","L'identité se raconte.","Identity is narrated."),
V("nuance","nuance","f","La nuance évite le cliché.","Nuance avoids cliché."),
V("cohérence","coherence","f","La cohérence vient des détails.","Coherence comes from details."),
V("revenir sur","to revisit","None","Revenons sur ce moment.","Let us revisit that moment."),
V("mettre en perspective","to put in perspective","None","Elle met son parcours en perspective.","She puts her path in perspective."),
V("assumer","to own","None","Il assume ses contradictions.","He owns his contradictions."),
V("réconcilier","to reconcile","None","Le texte réconcilie deux voix.","The text reconciles two voices."),
V("désormais","from now on","None","Désormais, elle écrit en français.","From now on, she writes in French."),
V("en définitive","ultimately","None","En définitive, le récit libère.","Ultimately, the narrative frees.")]

lessons=[]
lessons.append(mk(1,"Identity","identity and belonging",L1,[G("Identity and narrative","Identity is not a fixed list; it is built through stories.","Je suis à la fois ici et ailleurs.","Le récit donne forme à l'appartenance."),G("Se sentir and se reconnaître","Use se sentir + adjective and se reconnaître dans + noun.","Je me sens chez moi ici.","Elle se reconnaît dans ce récit.")],"Je suis à la fois française et algérienne, et cela ne me divise pas.","I am both French and Algerian, and that does not divide me.","Complete with the correct reflexive form.","Je ___ à la fois ici et ailleurs.",["me sens","se sens","sens","sent"],"me sens","Se sentir is reflexive: je me sens.","Write a paragraph about a dual belonging without simplifying it.",["I named two belongings.","I used a reflexive verb.","I avoided a cliché."],input_fr="Mon identité ne se résume pas à un passeport. Elle se construit dans les langues, les repas et les récits de ma famille.",input_en="My identity cannot be reduced to a passport. It is built through languages, meals and my family's stories.",input_checks=[("What does the writer say identity is built through?","Languages, meals and family stories","A passport","A single language","Official documents")],input_mediation="Explain how the writer describes identity without using the word 'passport'."))
lessons.append(mk(2,"Memory","childhood and place",L2,[G("Passé composé and imparfait","Use the passé composé for completed events and the imparfait for background and habits.","Nous passions l'été dehors.","Ma famille a déménagé en 1998."),G("Time markers","Autrefois and souvent signal habit; soudain signals a change.","Autrefois, la rue était calme.","Soudain, tout a changé.")],"Nous passions l'été dehors, puis ma famille a déménagé.","We used to spend the summer outside, then my family moved.","Complete with the imparfait form.","Quand j'étais enfant, nous ___ souvent dans la cour.",["jouions","jouons","avons joué","jouerons"],"jouions","The imparfait describes a repeated childhood habit.","Write a short childhood memory that includes one sudden change.",["I set the scene in the imparfait.","I used one completed event.","I included a time marker."],input_fr="Chaque été, nous jouions dans la cour jusqu'au soir. Un jour, la famille a déménagé et le quartier est devenu un souvenir.",input_en="Every summer, we played in the yard until evening. One day, the family moved and the neighbourhood became a memory.",input_checks=[("What changed the childhood routine?","The family moved","The school closed","A neighbour left","The yard was rebuilt")],input_mediation="Retell the change in two sentences, keeping the contrast between habit and event."))
lessons.append(mk(3,"Narrative voice","point of view and tense",L3,[G("Tense harmony","Keep past narration coherent; use the plus-que-parfait for an earlier memory.","Elle raconte ce qu'elle avait vu.","Peu à peu, la langue a disparu."),G("Discourse markers","Alors que, peu à peu and soudain organise contrast and change.","Alors que tout changeait, elle restait.","Peu à peu, le souvenir revient.")],"Alors que tout changeait, elle gardait le même rituel.","Whereas everything changed, she kept the same ritual.","Choose the marker that expresses contrast.","___ tout changeait, elle restait fidèle au rituel.",["Alors que","Parce que","Afin de","Pendant"],"Alors que","Alors que introduces a contrast between two ongoing situations.","Rewrite a memory from another person's point of view in 120 words.",["I changed the narrator.","I kept the chronology clear.","I used one contrast marker."],input_fr="Le narrateur ne dit pas tout. Il revient sur une odeur de pain, puis sur une porte fermée. Le lecteur doit reconstruire ce que la famille tait.",input_en="The narrator does not say everything. He returns to the smell of bread, then to a closed door. The reader must reconstruct what the family conceals.",input_checks=[("What must the reader reconstruct?","What the family conceals","The narrator's age","The recipe","The address")],input_mediation="Explain how the narrator creates mystery without stating it directly."))
lessons.append(mk(4,"The interview","oral history and consent",L4,[G("Open and follow-up questions","Open questions invite narrative; follow-ups ask for a precise detail.","Pouvez-vous préciser ce moment ?","Qu'est-ce que cela a changé pour vous ?"),G("Reported speech","In reported speech, pronouns and tenses shift.","Elle m'a dit qu'elle était arrivée en hiver.","Il a expliqué qu'il avait eu peur.")],"Pouvez-vous préciser ce qui s'est passé ce jour-là ?","Can you specify what happened that day?","Choose the polite follow-up question.","___ préciser ce moment ?",["Pouvez-vous","Vous pouvez","Peux-tu","Pourriez"],"Pouvez-vous","Pouvez-vous is the formal register for an interview.","Write five interview questions for an oral-history project.",["I used open questions.","I included one follow-up.","I respected the formal register."],dialogue=dict(block=dict(id=U+"-l4-block-dialogue",kind="Dialogue",title="Recording a family memory",fr="Enquêtrice : Pouvez-vous me raconter votre arrivée ?\nTémoin : Je suis arrivée en hiver, avec une valise seulement.\nEnquêtrice : Qu'est-ce qui vous a le plus surpris ?\nTémoin : Le silence dans les escaliers.",en="Interviewer: Can you tell me about your arrival?\nWitness: I arrived in winter, with only one suitcase.\nInterviewer: What surprised you most?\nWitness: The silence on the stairs.",ipa=None,audioFile="media/audio/"+U+"-l4-block-dialogue.mp3"),completion=dict(prompt="Choose the question that asks for a precise detail.",fr="___ ce qui vous a le plus surpris ?",options=["Qu'est-ce qui","Où est","Combien","Qui est"],answer="Qu'est-ce qui",explanation="The formal interview context calls for an open question about the experience.")),extra=[dict(id=U+"-l4-spk-mini",kind="MinimalPair",title="mémoire and mémorable",french="mémoire / mémorable",englishGuidance="Listen for the final vowel and stress.",checklist=["I heard the difference.","I repeated both forms.","I used mémoire in a sentence."],guidance="Mémoire is a noun; mémorable is an adjective.",modelItemId=None),dict(id=U+"-l4-spk-rhyt",kind="RhythmGuidance",title="Interview question rhythm",french="Pouvez-vous préciser ce qui vous a le plus surpris ?",englishGuidance="Group the question into two breath units.",checklist=["I paused after préciser.","I kept the question rising.","I used a polite register."],guidance="Keep the formal question clear and unhurried.",modelItemId=None)],input_fr="Enquêtrice : Pouvez-vous me raconter votre arrivée ? Témoin : Je suis arrivée en hiver, avec une valise seulement. Enquêtrice : Qu'est-ce qui vous a le plus surpris ? Témoin : Le silence dans les escaliers.",input_en="Interviewer: Can you tell me about your arrival? Witness: I arrived in winter, with only one suitcase. Interviewer: What surprised you most? Witness: The silence on the stairs.",input_checks=[("What surprised the witness most?","The silence on the stairs","The winter","The suitcase","The interviewer")],input_mediation="Summarise the witness's arrival in one formal sentence."))
lessons.append(mk(5,"The memoir","collective memory and family silence",L5,[G("Emphasis","Cleft sentences bring a detail into focus.","C'est ce silence qui hante le récit.","Ce que la famille tait, c'est la peur."),G("Concession","Malgré and bien que acknowledge difficulty without resolving it.","Malgré le silence, elle écrit.","Bien que le passé ressurgisse, elle avance.")],"C'est ce silence qui structure le récit familial.","It is this silence that structures the family narrative.","Complete with the correct conjunction.","___ le silence, elle continue d'écrire.",["Malgré","Parce que","Afin de","Pendant"],"Malgré","Malgré + noun expresses concession.","Write a 180-word memoir extract about a family silence.",["I named the silence.","I used one cleft sentence.","I kept the narrator's voice consistent."],reading=[dict(title="The house that remembers",fr="La maison de mon enfance ne ressemblait pas aux maisons des cartes postales. Elle était étroite, sombre, et pourtant elle contenait tout ce que ma famille avait voulu oublier. Ma grand-mère y avait vécu après l'exil. Elle ne parlait jamais de la traversée, mais elle gardait une valise vide sous son lit. Nous savions qu'il ne fallait pas la toucher.\n\nQuand j'ai commencé à écrire, j'ai cru que je raconterais sa vie. J'ai vite compris que je racontais surtout son silence. Les archives officielles donnaient des dates, des adresses, des professions. Elles ne disaient rien de la peur dans les escaliers, ni de la manière dont ma grand-mère comptait les jours. La mémoire collective célébrait l'arrivée ; la mémoire familiale se construisait autour de ce qui n'avait pas été dit.\n\nUn jour, ma mère m'a raconté une scène minuscule : à l'école, on avait demandé à ma grand-mère d'où elle venait. Elle avait répondu le nom d'un village, puis s'était tue. Ce silence-là n'était pas une absence de mots. C'était une décision. En écrivant, je ne voulais pas combler ce silence, mais lui donner une forme. Le récit ne répare pas tout. Il permet au moins de ne plus faire comme si la valise était vide.",en="The house of my childhood did not look like the houses on postcards. It was narrow, dark, and yet it contained everything my family had wanted to forget. My grandmother had lived there after exile. She never spoke of the crossing, but she kept an empty suitcase under her bed. We knew not to touch it.\n\nWhen I began to write, I thought I would tell her life. I soon understood that I was telling her silence. Official archives gave dates, addresses, occupations. They said nothing about the fear on the stairs, nor about the way my grandmother counted the days. Collective memory celebrated the arrival; family memory was built around what had not been said.\n\nOne day, my mother told me a tiny scene: at school, my grandmother had been asked where she came from. She had answered with the name of a village, then fallen silent. That silence was not an absence of words. It was a decision. In writing, I did not want to fill that silence, but to give it a form. Narrative does not repair everything. It at least allows us to stop pretending the suitcase was empty."),],checks=[("What did the grandmother keep under her bed?","An empty suitcase","A diary","A photograph","A letter"),("What does the narrator say collective memory celebrated?","The arrival","The silence","The school","The village"),("What does the narrator want to do with the silence?","Give it a form","Erase it","Sell it","Explain it away")],input_fr="La mémoire familiale ne se confond pas avec la mémoire collective. La première se transmet par des gestes, des silences et des objets ; la seconde choisit ce qu'elle commémore.",input_en="Family memory is not the same as collective memory. The first is transmitted through gestures, silences and objects; the second chooses what it commemorates.",input_checks=[("How is family memory transmitted?","Through gestures, silences and objects","Through official archives","Through school lessons","Through celebrations")],input_mediation="Explain the difference between the two kinds of memory in one sentence."))
lessons.append(mk(6,"Consolidation: perform and reflect","synthesis and self-assessment",L6,[G("Synthesis","A conclusion should connect the personal narrative to a wider question.","En définitive, le récit relie l'intime et le collectif.","Ce parcours montre que l'identité se transforme."),G("Reflection","Use nuanced evaluation rather than a simple lesson.","Le texte assume ses contradictions.","La réconciliation reste fragile.")],"En définitive, le récit relie l'intime et le collectif sans les confondre.","Ultimately, the narrative connects the personal and the collective without confusing them.","Choose the phrase that introduces a conclusion.","___ , le récit relie l'intime et le collectif.",["En définitive","Par exemple","D'abord","Puisque"],"En définitive","En définitive introduces a synthesis.","Write a 200-word memoir ending and a short reflection on your choices.",["I connected personal and collective memory.","I used one concession.","I explained one narrative choice."],input_fr="Écrire sur sa famille, c'est accepter que le récit ne soit jamais complet. La mémoire choisit, oublie et revient. Le texte peut nommer ce mouvement au lieu de le masquer.",input_en="Writing about one's family means accepting that the narrative is never complete. Memory selects, forgets and returns. The text can name this movement instead of hiding it.",input_checks=[("What must a family narrative accept?","That it is never complete","That it is official","That it is neutral","That it is short")],input_mediation="Present your memoir plan and justify one narrative choice."))

can_do=[
dict(text="Follow a personal narrative about identity and identify its point of view.",mode="Reception",skills=["Listening"]),
dict(text="Interpret a memoir extract and distinguish personal from collective memory.",mode="Reception",skills=["Meaning"]),
dict(text="Describe a dual belonging with precise, non-stereotyped language.",mode="Production",skills=["Production"]),
dict(text="Conduct or answer an oral-history interview with an appropriate register.",mode="Production",skills=["Production"]),
dict(text="Write a coherent memoir extract that shapes a family silence.",mode="Production",skills=["Production"]),
dict(text="Explain how memory and narrative construct identity to a partner.",mode="Mediation",skills=["Production"])]

spec=dict(id=U, level="C1", title="Identity, memory and culture", description="Advanced French for interpreting and producing personal and collective memory narratives.", difficulty_band="C1",
    can_do=can_do, lessons=lessons, inputs=[l["input"] for l in lessons],
    task=dict(title="Memoir or speech", scenario="You are contributing to a family-memory archive. Write a short memoir extract or a speech that explores one family silence without inventing facts.", input_ids=[U+"-in-05",U+"-in-06"], prompt="Écrivez un extrait de mémoire ou un discours de 220 à 260 mots. Nommez un silence familial, situez-le dans un contexte précis et réfléchissez à ce que votre récit ne peut pas dire.", model="Ma grand-mère gardait une valise vide sous son lit. Nous ne savions pas si elle attendait un départ ou si elle refusait d'oublier une arrivée. En écrivant, j'ai compris que je ne raconterais pas sa vie, mais la forme de son silence. Le récit ne répare pas tout ; il nous empêche au moins de faire comme si la valise était vide.", rubric=[dict(id=U+"-task-01-rub-01",text="The text names a specific family silence.",guidance="Look for a concrete object, scene or omission."),dict(id=U+"-task-01-rub-02",text="The context is precise and situated.",guidance="Check dates, places or relationships."),dict(id=U+"-task-01-rub-03",text="The reflection acknowledges what cannot be said.",guidance="Look for a limit, concession or unresolved point."),dict(id=U+"-task-01-rub-04",text="The register and narrative voice are coherent.",guidance="Read aloud and check shifts in tone.")], reflection="Which part of the silence did you choose not to explain, and why?", cumulative_title="Identity and memory cumulative check"),
    spirals=[dict(id=U+"-spiral-01",fromLessonId=U+"-l1",toLessonId="c1-u3-l1",itemIds=["c1-u3-l1-ex-mc-01"],note="Recycle academic hedging when describing identity."),dict(id=U+"-spiral-02",fromLessonId=U+"-l5",toLessonId="b2-u6-l1",itemIds=["b2-u6-l1-ex-mc-01"],note="Recycle cultural interpretation vocabulary.")])

build(spec, os.path.join(os.path.dirname(__file__), "..", "..", "content", "units", U+".json"))
print("built", U)
