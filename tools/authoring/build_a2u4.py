import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from unit_builder import build
from make_lesson import lesson, vocab as v

U = "a2-u4"

def mk(title, topic, summary, objectives, grammar, blocks, vs, ex, inp,
       extra=None, dialogue=None, reading=None, reading_checks=None, dialogue_completion=None):
    ofr, oen, wfr, wen, efr, een, lfr, len_, pfr, pen, prfr, pren, rfr, ren, sec = blocks
    return lesson(title=title, topic=topic, summary=summary, objectives=objectives,
        grammar=grammar, objective_fr=ofr, objective=oen, warmup_fr=wfr, warmup=wen,
        example_fr=efr, example=een, listening_fr=lfr, listening=len_,
        practice_fr=pfr, practice=pen, prompt_fr=prfr, prompt=pren,
        recap_fr=rfr, recap=ren, section_objective=sec, vocab=vs,
        extra_speaking=extra, dialogue=dialogue, reading=reading,
        reading_checks=reading_checks, dialogue_completion=dialogue_completion,
        **ex, input=inp)

L1 = [
 v("tête","head","f","J'ai mal à la tête.","I have a headache."),
 v("dos","back","m","Mon dos est douloureux.","My back is sore."),
 v("gorge","throat","f","J'ai mal à la gorge.","I have a sore throat."),
 v("ventre","stomach","m","Le ventre est gonflé.","The stomach is swollen."),
 v("jambe","leg","f","Ma jambe est lourde.","My leg feels heavy."),
 v("bras","arm","m","Il porte un sac sur le bras.","He carries a bag on his arm."),
 v("main","hand","f","Lavez-vous les mains.","Wash your hands."),
 v("pied","foot","m","J'ai mal au pied.","My foot hurts."),
 v("œil","eye","m","J'ai un œil rouge.","I have a red eye."),
 v("oreille","ear","f","L'oreille gauche est sensible.","The left ear is sensitive."),
 v("nez","nose","m","Mon nez coule.","My nose is running."),
 v("bouche","mouth","f","Ouvrez la bouche.","Open your mouth."),
 v("dent","tooth","f","La dent du fond fait mal.","The back tooth hurts."),
 v("doigt","finger","m","Le doigt est coupé.","The finger is cut."),
 v("épaule","shoulder","f","Mon épaule est raide.","My shoulder is stiff."),
 v("genou","knee","m","Le genou est enflé.","The knee is swollen."),
]
L2 = [
 v("avoir mal à la tête","to have a headache",None,"J'ai mal à la tête depuis hier.","I have had a headache since yesterday."),
 v("avoir mal au dos","to have a sore back",None,"Elle a mal au dos.","She has a sore back."),
 v("avoir mal à la gorge","to have a sore throat",None,"Il a mal à la gorge.","He has a sore throat."),
 v("avoir mal au ventre","to have a stomach ache",None,"J'ai mal au ventre.","I have a stomach ache."),
 v("avoir mal aux dents","to have toothache",None,"Mon frère a mal aux dents.","My brother has toothache."),
 v("avoir mal aux pieds","to have sore feet",None,"Après la marche, j'ai mal aux pieds.","After the walk, my feet hurt."),
 v("fièvre","fever","f","J'ai de la fièvre.","I have a fever."),
 v("toux","cough","f","La toux est sèche.","The cough is dry."),
 v("rhume","cold","m","J'ai un rhume.","I have a cold."),
 v("fatigue","tiredness","f","La fatigue augmente le soir.","The tiredness increases in the evening."),
 v("douleur","pain","f","La douleur est forte.","The pain is severe."),
 v("migraine","migraine","f","Une migraine me réveille.","A migraine wakes me up."),
 v("crampe","cramp","f","J'ai une crampe à la jambe.","I have a cramp in my leg."),
 v("blessure","injury","f","La blessure est petite.","The injury is small."),
 v("symptôme","symptom","m","Ce symptôme est courant.","This symptom is common."),
 v("se sentir mal","to feel unwell",None,"Je me sens mal après le repas.","I feel unwell after the meal."),
]
L3 = [
 v("médecin","doctor","m","Je vois le médecin demain.","I am seeing the doctor tomorrow."),
 v("rendez-vous","appointment","m","J'ai un rendez-vous à dix heures.","I have an appointment at ten."),
 v("cabinet","doctor's office","m","Le cabinet est au premier étage.","The office is on the first floor."),
 v("ordonnance","prescription","f","Le médecin écrit une ordonnance.","The doctor writes a prescription."),
 v("pharmacie","pharmacy","f","La pharmacie est à côté.","The pharmacy is next door."),
 v("médicament","medicine","m","Prenez ce médicament après le repas.","Take this medicine after the meal."),
 v("comprimé","tablet","m","Un comprimé le matin.","One tablet in the morning."),
 v("sirop","syrup","m","Le sirop calme la toux.","The syrup soothes the cough."),
 v("repos","rest","m","Le repos est important.","Rest is important."),
 v("examen","examination","m","L'examen est rapide.","The examination is quick."),
 v("tension","blood pressure","f","La tension est normale.","The blood pressure is normal."),
 v("température","temperature","f","La température est élevée.","The temperature is high."),
 v("allergie","allergy","f","J'ai une allergie aux arachides.","I have a peanut allergy."),
 v("traitement","treatment","m","Le traitement dure cinq jours.","The treatment lasts five days."),
 v("assurance","insurance","f","L'assurance couvre la visite.","Insurance covers the visit."),
 v("urgence","emergency","f","En cas d'urgence, appelez le 15.","In an emergency, call 15."),
]
L4 = [
 v("pharmacien","pharmacist","m","Le pharmacien donne un conseil.","The pharmacist gives advice."),
 v("conseil","advice","m","Merci pour votre conseil.","Thank you for your advice."),
 v("dose","dose","f","Respectez la dose indiquée.","Follow the stated dose."),
 v("matin","morning","m","Prenez-le le matin.","Take it in the morning."),
 v("soir","evening","m","Un comprimé le soir.","One tablet in the evening."),
 v("avant le repas","before the meal",None,"Prenez ce sirop avant le repas.","Take this syrup before the meal."),
 v("après le repas","after the meal",None,"Ce comprimé se prend après le repas.","This tablet is taken after the meal."),
 v("effet secondaire","side effect","m","Cet effet secondaire est rare.","This side effect is rare."),
 v("renouvellement","renewal","m","Le renouvellement est possible.","The renewal is possible."),
 v("crème","cream","f","Appliquez la crème deux fois par jour.","Apply the cream twice a day."),
 v("spray","spray","m","Un spray dans chaque narine.","One spray in each nostril."),
 v("pansement","bandage","m","Changez le pansement demain.","Change the bandage tomorrow."),
 v("vitamine","vitamin","f","Cette vitamine soutient l'immunité.","This vitamin supports immunity."),
 v("hydratation","hydration","f","L'hydratation est essentielle.","Hydration is essential."),
 v("sommeil","sleep","m","Le sommeil aide à récupérer.","Sleep helps recovery."),
 v("consulter","to consult",None,"Consultez un médecin si la douleur continue.","Consult a doctor if the pain continues."),
]
L5 = [
 v("sport","sport","m","Je fais du sport trois fois par semaine.","I play sport three times a week."),
 v("marche","walking","f","La marche est une activité simple.","Walking is a simple activity."),
 v("vélo","bicycle","m","Je vais au travail à vélo.","I go to work by bicycle."),
 v("nager","to swim",None,"J'aime nager le samedi.","I like swimming on Saturdays."),
 v("dormir","to sleep",None,"Il faut dormir sept heures.","You need to sleep seven hours."),
 v("manger","to eat",None,"Mangez des légumes chaque jour.","Eat vegetables every day."),
 v("légumes","vegetables","m","Les légumes sont frais.","The vegetables are fresh."),
 v("fruits","fruit","m","Je mange deux fruits par jour.","I eat two pieces of fruit a day."),
 v("eau","water","f","Buvez beaucoup d'eau.","Drink plenty of water."),
 v("stress","stress","m","Le stress fatigue le corps.","Stress tires the body."),
 v("écran","screen","m","Évitez les écrans le soir.","Avoid screens in the evening."),
 v("pause","break","f","Faites une pause toutes les heures.","Take a break every hour."),
 v("routine","routine","f","Une routine régulière aide.","A regular routine helps."),
 v("équilibre","balance","m","Cherchez un équilibre simple.","Look for a simple balance."),
 v("forme","fitness","f","Je suis en bonne forme.","I am in good shape."),
 v("habitude","habit","f","Cette habitude est saine.","This habit is healthy."),
]
L6 = [
 v("santé","health","f","La santé demande de l'attention.","Health requires attention."),
 v("bien-être","well-being","m","Le bien-être passe par le repos.","Well-being comes through rest."),
 v("prévention","prevention","f","La prévention évite des problèmes.","Prevention avoids problems."),
 v("bilan","check-up","m","Je fais un bilan chaque année.","I have a check-up every year."),
 v("vaccin","vaccine","m","Le vaccin est recommandé.","The vaccine is recommended."),
 v("progrès","progress","m","Je vois un progrès réel.","I see real progress."),
 v("objectif","goal","m","Mon objectif est de marcher plus.","My goal is to walk more."),
 v("repas","meal","m","Le repas du soir est léger.","The evening meal is light."),
 v("activité","activity","f","Cette activité me détend.","This activity relaxes me."),
 v("médecin traitant","family doctor","m","Mon médecin traitant me connaît.","My family doctor knows me."),
 v("pharmacie de garde","on-call pharmacy","f","La pharmacie de garde est ouverte.","The on-call pharmacy is open."),
 v("douleur chronique","chronic pain","f","La douleur chronique fatigue.","Chronic pain is tiring."),
 v("sommeil régulier","regular sleep","m","Un sommeil régulier aide.","Regular sleep helps."),
 v("alimentation","diet","f","Une bonne alimentation compte.","A good diet matters."),
 v("écoute","listening","f","L'écoute du corps est utile.","Listening to your body is useful."),
 v("équipe médicale","medical team","f","L'équipe médicale est attentive.","The medical team is attentive."),
]

grammar1 = [
 dict(title="Avoir mal à", explanation="Use avoir mal à + body part. à contracts to au with masculine singular and aux with plural.", examples=["J'ai mal à la tête.","Il a mal au dos.","Elle a mal aux dents."]),
 dict(title="Depuis", explanation="Use depuis with a duration or starting point: depuis hier, depuis deux jours.", examples=["J'ai mal depuis hier.","Il tousse depuis trois jours.","Elle est fatiguée depuis lundi."]),
]
grammar2 = [
 dict(title="Avoir mal au, à la, aux", explanation="Choose au for masculine singular, à la for feminine singular, aux for plural.", examples=["J'ai mal au genou.","J'ai mal à la gorge.","J'ai mal aux pieds."]),
 dict(title="Questions about pain", explanation="Ask où, depuis quand and comment to understand a symptom.", examples=["Où avez-vous mal ?","Depuis quand ?","Comment vous sentez-vous ?"]),
]
grammar3 = [
 dict(title="At the doctor", explanation="Use je voudrais + infinitive and j'ai besoin de to make a polite request.", examples=["Je voudrais un rendez-vous.","J'ai besoin d'un examen.","Je peux venir demain ?"]),
 dict(title="The imperative for advice", explanation="Give advice with the imperative: prenez, reposez-vous, ne prenez pas.", examples=["Prenez ce comprimé.","Reposez-vous aujourd'hui.","Ne prenez pas ce sirop."]),
]
grammar4 = [
 dict(title="Dose and frequency", explanation="Use un comprimé + time expression: le matin, le soir, toutes les six heures.", examples=["Un comprimé le matin.","Deux fois par jour.","Toutes les six heures."]),
 dict(title="Advice at the pharmacy", explanation="Use il faut + infinitive or the imperative to give clear instructions.", examples=["Il faut prendre ce sirop.","Appliquez la crème.","Évitez le soleil."]),
]
grammar5 = [
 dict(title="Il faut + infinitive", explanation="Il faut expresses necessity without naming a person.", examples=["Il faut dormir sept heures.","Il faut boire de l'eau.","Il faut faire une pause."]),
 dict(title="Devoir", explanation="Use devoir to say what someone must do: je dois, tu dois, il doit.", examples=["Je dois marcher davantage.","Tu dois te reposer.","Il doit éviter les écrans."]),
]
grammar6 = [
 dict(title="Sequencing advice", explanation="Use d'abord, ensuite, puis and enfin to order a routine.", examples=["D'abord, je me lève.","Ensuite, je marche.","Enfin, je me couche."]),
 dict(title="Cause and result", explanation="Use parce que for cause and donc for result.", examples=["Je suis fatigué parce que je dors mal.","Je dors mal, donc je suis fatigué.","Je marche parce que c'est bon pour la santé."]),
]

def ex(focus_fr, focus_example, focus_options, focus_answer, focus_explanation,
       listen, listen_options, listen_explanation,
       fill_prompt, fill_fr, fill_options, fill_answer, fill_explanation,
       wo_prompt, wo_answer, wo_explanation,
       tr_prompt, tr_fr, tr_en, tr_acceptable, tr_explanation,
       dictation, dictation_explanation, writing_prompt, writing_checklist, writing_explanation,
       reading_checks=None, dialogue_completion=None):
    d = dict(focus_fr=focus_fr, focus_options=focus_options,
        focus_answer=focus_answer, focus_explanation=focus_explanation,
        listen_options=listen_options, listen_explanation=listen_explanation,
        fill_prompt=fill_prompt, fill_fr=fill_fr, fill_options=fill_options,
        fill_answer=fill_answer, fill_explanation=fill_explanation,
        word_order=dict(prompt=wo_prompt, answer=wo_answer, explanation=wo_explanation),
        translation=dict(prompt=tr_prompt, fr=tr_fr, en=tr_en, acceptable=tr_acceptable, explanation=tr_explanation),
        dictation=dictation, dictation_explanation=dictation_explanation,
        writing=dict(prompt=writing_prompt, checklist=writing_checklist, explanation=writing_explanation))
    if reading_checks is not None: d["reading_checks"] = reading_checks
    if dialogue_completion is not None: d["dialogue_completion"] = dialogue_completion
    return d

def inp(title, mode, fr, en, checks, mediation):
    return dict(title=title, mode=mode, fr=fr, en=en, checks=checks, mediation=mediation)

def chk(prompt, *args):
    options = list(args[0]) if len(args) == 3 and isinstance(args[0], list) else list(args[:-2])
    answer, explanation = args[-2], args[-1]
    return dict(prompt=prompt, options=options, answer=answer, explanation=explanation)

L1s = mk("The body", "Body vocabulary", "Name the main parts of the body and say where it hurts.",
 ["Name ten body parts", "Use avoir mal à correctly", "Ask where someone has pain"],
 grammar1,
 ("Je vais nommer les parties du corps.","I will name body parts.","Montrez votre main et votre pied.","Point to your hand and foot.","J'ai mal à la tête.","I have a headache.","Le médecin demande : où avez-vous mal ?","The doctor asks: where does it hurt?","Montrez la partie du corps qui fait mal.","Point to the body part that hurts.","Dites où vous avez mal, en une phrase.","Say where you have pain in one sentence.","Aujourd'hui : la tête, le dos et les jambes.","Today: head, back and legs.","Nommer le corps et localiser la douleur."),
 L1,
 ex("tête","J'ai mal à la tête.",["head","hand","foot","back"],"head","Tête means head.",
    "J'ai mal au ventre.",["J'ai mal au ventre.","J'ai mal à la tête.","J'ai mal aux dents.","J'ai mal au dos."],"You hear ventre, the stomach.",
    "Complete with the correct form of avoir mal à.","J'ai mal ___ tête.",["à la","au","aux","à"],"à la","Tête is feminine, so use à la.",
    "Put the words in order.","J'ai mal au dos","Use avoir mal au + masculine noun.", 
    "Translate this French sentence into English.","J'ai mal à la gorge.","I have a sore throat.",["I have a sore throat","My throat hurts"],"Avoir mal à la gorge means to have a sore throat.",
    "J'ai mal à la tête et au dos.", "I have a headache and a sore back.",
    "Write three sentences saying where you have pain. Self-assessment only; no automatic scoring.",["I named three body parts.","I used avoir mal à correctly.","I checked au, à la and aux."],"Use the body vocabulary and the grammar box."),
 inp("Body and pain notice","Reading","Le corps humain : la tête, le dos, les jambes et les bras. En cas de douleur, montrez la zone au médecin.","A short notice about body parts and pain.",[chk("Which parts are named?","Les jambes et les bras","Les jambes et les bras","Les yeux et les oreilles","Les dents et les pieds","Les mains et les genoux"),chk("What should you do with pain?","Montrer la zone","Montrer la zone","Ignorer la douleur","Prendre un avion","Dormir dehors")],"Explain to a partner where the pain is."),)

L2s = mk("Aches and pains", "Symptoms", "Describe common symptoms and say how long they have lasted.",
 ["Describe five symptoms", "Use depuis with a duration", "Understand a short symptom message"],
 grammar2,
 ("Je vais décrire des symptômes simples.","I will describe simple symptoms.","Depuis quand avez-vous mal ?","Since when have you had pain?","J'ai mal à la tête depuis hier.","I have had a headache since yesterday.","J'ai de la fièvre et une toux sèche.","I have a fever and a dry cough.","Décrivez deux symptômes.","Describe two symptoms.","Écrivez un message de trois phrases à votre médecin.","Write a three-sentence message to your doctor.","Aujourd'hui : la douleur, la fièvre et la fatigue.","Today: pain, fever and tiredness.","Décrire des symptômes et leur durée."),
 L2,
 ex("fièvre","J'ai de la fièvre.",["fever","cough","cold","pain"],"fever","Fièvre means fever.",
    "J'ai une toux sèche.",["J'ai une toux sèche.","J'ai un rhume.","J'ai mal aux dents.","J'ai une crampe."],"You hear toux sèche, a dry cough.",
    "Complete with depuis.","J'ai mal ___ hier.",["depuis","pour","dans","avec"],"depuis","Depuis marks the starting point.",
    "Put the words in order.","J'ai mal à la tête depuis hier","Start with the symptom, then depuis.", 
    "Translate this French sentence into English.","Elle a de la fièvre depuis deux jours.","She has had a fever for two days.",["She has had a fever for two days","She has a fever for two days"],"Depuis deux jours means for two days.",
    "J'ai un rhume et une toux sèche.", "I have a cold and a dry cough.",
    "Write a short message to a doctor describing two symptoms and their duration. Self-assessment only; no automatic scoring.",["I described two symptoms.","I used depuis.","I asked for advice."],"Use the symptom vocabulary and depuis."),
 inp("Aches notice","Reading","Vous avez mal à la tête depuis hier ? Reposez-vous, buvez de l'eau et surveillez la fièvre. Si la douleur continue, consultez un médecin.","A short notice about headache and fever.",[chk("What should you do first?","Rest and drink water","Rest and drink water","Go to work","Take a long walk","Eat a large meal"),chk("When should you consult a doctor?","If the pain continues","If the pain continues","Immediately every time","After one hour","Never")],"Explain the advice to a friend in one sentence."),)

L3s = mk("At the doctor", "Appointments", "Make an appointment, describe symptoms and understand simple instructions.",
 ["Ask for an appointment", "Describe symptoms clearly", "Understand a prescription instruction"],
 grammar3,
 ("Je vais demander un rendez-vous.","I will ask for an appointment.","Bonjour, je voudrais un rendez-vous.","Hello, I would like an appointment.","Le médecin me demande depuis quand j'ai mal.","The doctor asks since when I have had pain.","Je voudrais un rendez-vous demain matin.","I would like an appointment tomorrow morning.","Demandez un rendez-vous au téléphone.","Ask for an appointment on the phone.","Écrivez trois phrases pour expliquer votre problème.","Write three sentences explaining your problem.","Aujourd'hui : le rendez-vous, l'examen et l'ordonnance.","Today: appointment, examination and prescription.","Prendre rendez-vous et expliquer un symptôme."),
 L3,
 ex("ordonnance","Le médecin écrit une ordonnance.",["prescription","appointment","pharmacy","fever"],"prescription","Ordonnance means prescription.",
    "Je voudrais un rendez-vous demain.",["Je voudrais un rendez-vous demain.","Le cabinet est fermé.","J'ai mal aux dents.","Prenez ce comprimé."],"You hear rendez-vous demain.",
    "Complete with the correct article.","J'ai besoin ___ ordonnance.",["d'une","du","des","de"],"d'une","Ordonnance is feminine singular.",
    "Put the words in order.","Je voudrais un rendez-vous demain","Start with the polite request.", 
    "Translate this French sentence into English.","Le médecin me donne une ordonnance.","The doctor gives me a prescription.",["The doctor gives me a prescription","The doctor gives me a prescription."],"Ordonnance means prescription.",
    "J'ai un rendez-vous au cabinet à dix heures.", "I have an appointment at the office at ten.",
    "Write a telephone message asking for an appointment and describing one symptom. Self-assessment only; no automatic scoring.",["I asked for an appointment.","I described one symptom.","I gave a time."],"Use je voudrais and the symptom phrases."),
 inp("Appointment call","Listening","Bonjour, le cabinet est ouvert de neuf heures à midi. Pour un rendez-vous, laissez un message avec votre nom et votre numéro.","A voicemail greeting from a doctor's office.",[chk("When is the office open?","From nine to noon","From nine to noon","From noon to six","All night","Only on Sunday"),chk("What should you leave?","Your name and number","Your name and number","Your address only","A prescription","A payment")],"Tell a partner how to leave an appointment message."),
 extra=[dict(kind="MinimalPair",title="u and ou",french="tu / tout",guidance="Round the lips for tout; keep tu short and tight.",checklist=["I rounded my lips for tout.","I kept tu short.","I heard the difference."])] if False else None,
 dialogue=dict(title="Au cabinet",fr="— Bonjour, j'ai rendez-vous à dix heures.\n— Votre nom, s'il vous plaît ?\n— Marie Dupont.\n— Très bien. Le médecin vous attend.",en="— Hello, I have an appointment at ten.\n— Your name, please?\n— Marie Dupont.\n— Very good. The doctor is waiting for you."),
 dialogue_completion=dict(prompt="Choose the question at the reception desk.",fr="___ votre nom, s'il vous plaît ?",options=["Quel est","Où est","Combien","Pourquoi"],answer="Quel est",explanation="At a reception desk, the receptionist asks Quel est votre nom ? in this formal context."),
)

L4s = mk("Pharmacy advice", "Medicine instructions", "Ask for medicine and understand dose, timing and warnings.",
 ["Understand a medicine label", "Ask for advice at the pharmacy", "Explain a dose to someone else"],
 grammar4,
 ("Je vais demander un conseil au pharmacien.","I will ask the pharmacist for advice.","Bonjour, j'ai une ordonnance.","Hello, I have a prescription.","Prenez un comprimé le matin et un le soir.","Take one tablet in the morning and one in the evening.","Le pharmacien explique la dose et les précautions.","The pharmacist explains the dose and precautions.","Demandez un médicament pour la toux.","Ask for a cough medicine.","Écrivez les instructions pour un ami.","Write the instructions for a friend.","Aujourd'hui : la dose, le moment et les précautions.","Today: dose, timing and precautions.","Comprendre et expliquer un traitement simple."),
 L4,
 ex("comprimé","Prenez un comprimé le matin.",["tablet","syrup","cream","spray"],"tablet","Comprimé means tablet.",
    "Appliquez la crème deux fois par jour.",["Appliquez la crème deux fois par jour.","Prenez un comprimé le soir.","Utilisez un spray.","Changez le pansement."],"You hear crème and deux fois par jour.",
    "Complete with the correct frequency.","Prenez un comprimé ___ le repas.",["après","dans","sur","pour"],"après","Après le repas means after the meal.",
    "Put the words in order.","Prenez ce comprimé après le repas","Start with the imperative.", 
    "Translate this French sentence into English.","Appliquez la crème matin et soir.","Apply the cream morning and evening.",["Apply the cream morning and evening","Apply the cream in the morning and evening"],"Matin et soir means morning and evening.",
    "Un comprimé le matin, un le soir.", "One tablet in the morning, one in the evening.",
    "Write four instructions for taking a medicine safely. Self-assessment only; no automatic scoring.",["I gave a dose.","I gave a time.","I added a warning."],"Use the pharmacy vocabulary and the imperative."),
 inp("Pharmacy label","Reading","Traitement : un comprimé matin et soir, après le repas. Ne pas dépasser la dose. En cas d'effet secondaire, consultez le pharmacien.","A simple medicine label.",[chk("When should you take the tablet?","Morning and evening","Morning and evening","At noon only","Before bed only","Once a week"),chk("What should you do after a side effect?","Consult the pharmacist","Consult the pharmacist","Take two more tablets","Stop all water","Ignore it")],"Explain the label to a partner in two sentences."),
 extra=[dict(kind="MinimalPair",title="an and on",french="matin / menton",guidance="Matin ends with a nasal an; menton uses on.",checklist=["I made an clear.","I made on round.","I repeated both accurately."]),
        dict(kind="RhythmGuidance",title="Instruction rhythm",french="Prenez ce comprimé après le repas.",guidance="Stress the first syllable of each group and pause after comprimé.",checklist=["I grouped the words.","I paused after comprimé.","I kept a calm pace."])])

L5s = mk("Healthy habits", "Well-being", "Talk about sleep, food, exercise and simple healthy routines.",
 ["Name five healthy habits", "Use il faut and devoir", "Read a health-centre notice"],
 grammar5,
 ("Je vais parler de mes habitudes saines.","I will talk about healthy habits.","Qu'est-ce que vous faites pour rester en forme ?","What do you do to stay fit?","Il faut dormir sept heures et marcher chaque jour.","You need to sleep seven hours and walk every day.","Je dois boire plus d'eau et éviter les écrans le soir.","I must drink more water and avoid screens in the evening.","Donnez trois conseils simples.","Give three simple pieces of advice.","Écrivez votre routine santé en cinq phrases.","Write your health routine in five sentences.","Aujourd'hui : le sport, le sommeil et l'équilibre.","Today: sport, sleep and balance.","Parler de habitudes saines et donner des conseils."),
 L5,
 ex("sommeil","Le sommeil aide à récupérer.",["sleep","stress","screen","break"],"sleep","Sommeil means sleep.",
    "Il faut boire beaucoup d'eau.",["Il faut boire beaucoup d'eau.","Il faut éviter les légumes.","Il faut dormir trois heures.","Il faut rester devant l'écran."],"You hear boire beaucoup d'eau.",
    "Complete with the correct verb.","Il ___ dormir sept heures.",["faut","fait","est","a"],"faut","Il faut + infinitive expresses necessity.",
    "Put the words in order.","Il faut faire une pause chaque heure","Start with il faut.", 
    "Translate this French sentence into English.","Je dois marcher davantage.","I must walk more.",["I must walk more","I have to walk more"],"Devoir means must.",
    "Je dors sept heures et je marche chaque jour.", "I sleep seven hours and walk every day.",
    "Write your healthy routine in five sentences. Self-assessment only; no automatic scoring.",["I named five habits.","I used il faut or devoir.","I checked the vocabulary."],"Use the habit vocabulary and the grammar box."),
 inp("Health centre notice","Listening","Le centre de santé propose une marche le samedi matin. Inscription gratuite. Apportez une bouteille d'eau et portez des chaussures confortables.","A short health-centre announcement.",[chk("When is the walk?","Saturday morning","Saturday morning","Sunday evening","Friday noon","Every night"),chk("What should you bring?","Water and comfortable shoes","Water and comfortable shoes","A prescription","A laptop","A meal")],"Tell a friend about the walk in one sentence."),
 reading=[dict(title="A balanced week",fr="Pour rester en forme, je essaie de bouger chaque jour. Le lundi et le mercredi, je vais au travail à vélo. Le vendredi, je nage pendant trente minutes. Je dors environ sept heures et je mange des légumes à chaque repas. Le soir, je pose mon téléphone loin du lit. Le week-end, je marche avec un ami et je cuisine une soupe. Je ne suis pas parfait, mais cette routine me donne de l'énergie.",en="To stay fit, I try to move every day. On Monday and Wednesday, I cycle to work. On Friday, I swim for thirty minutes. I sleep about seven hours and eat vegetables at every meal. In the evening, I put my phone away from the bed. At the weekend, I walk with a friend and cook a soup. I am not perfect, but this routine gives me energy."),dict(title="Small changes",fr="Les grands changements sont difficiles. Commencez par une petite habitude : un verre d'eau au réveil, cinq minutes de marche après le déjeuner ou une pause sans écran. Si l'habitude tient une semaine, gardez-la et ajoutez-en une autre. La régularité compte plus que l'intensité.",en="Big changes are difficult. Start with one small habit: a glass of water on waking, a five-minute walk after lunch or a screen-free break. If the habit lasts a week, keep it and add another. Consistency matters more than intensity.")],
 reading_checks=[dict(prompt="How does the writer travel to work?",passage="Le lundi et le mercredi, je vais au travail à vélo.",options=["By bicycle","By bicycle","By car","On foot","By train"],answer="By bicycle",explanation="The text says à vélo."),dict(prompt="What does the writer do on Friday?",passage="Le vendredi, je nage pendant trente minutes.",options=["Swims for thirty minutes","Swims for thirty minutes","Runs for an hour","Cooks a soup","Cycles to work"],answer="Swims for thirty minutes",explanation="The text says je nage pendant trente minutes."),dict(prompt="What is the main message of the second text?",passage="La régularité compte plus que l'intensité.",options=["Small regular habits matter most","Small regular habits matter most","Intensity is everything","Change everything at once","Rest is unnecessary"],answer="Small regular habits matter most",explanation="The text recommends small habits and regularity.")])

L6s = mk("Review", "Consolidation", "Review symptoms, appointments, pharmacy advice and healthy habits.",
 ["Summarise a health problem", "Give clear advice", "Write a short health plan"],
 grammar6,
 ("Je vais réviser la santé et les habitudes.","I will review health and habits.","Quel est votre objectif santé ?","What is your health goal?","D'abord je décris le problème, ensuite je demande un conseil.","First I describe the problem, then I ask for advice.","Je veux dormir mieux et marcher plus.","I want to sleep better and walk more.","Résumez un problème de santé en trois phrases.","Summarise a health problem in three sentences.","Écrivez un plan santé simple pour la semaine.","Write a simple health plan for the week.","Aujourd'hui : réviser, expliquer et planifier.","Today: review, explain and plan.","Réviser la santé et produire un plan simple."),
 L6,
 ex("prévention","La prévention évite des problèmes.",["prevention","treatment","appointment","pain"],"prevention","Prévention means prevention.",
    "Je fais un bilan chaque année.",["Je fais un bilan chaque année.","Je ne dors jamais.","Je bois très peu d'eau.","J'évite tous les légumes."],"You hear bilan chaque année.",
    "Complete with the correct connector.","___ je me lève, ensuite je marche.",["D'abord","Enfin","Parce que","Donc"],"D'abord","D'abord starts a sequence.",
    "Put the words in order.","Je dois dormir et marcher davantage","Start with je dois.", 
    "Translate this French sentence into English.","La régularité compte plus que l'intensité.","Consistency matters more than intensity.",["Consistency matters more than intensity","Regularity matters more than intensity"],"Régularité means consistency or regularity.",
    "Je dors mieux et je marche chaque jour.", "I sleep better and walk every day.",
    "Write a simple health plan for the week with three actions. Self-assessment only; no automatic scoring.",["I gave three actions.","I used sequencing words.","I explained one reason."],"Use d'abord, ensuite, enfin and parce que."),
 inp("Review advice","Listening","Pour mieux dormir, évitez les écrans le soir et couchez-vous à une heure régulière. Si la fatigue continue, parlez-en à votre médecin.","Short review advice about sleep.",[chk("What should you avoid in the evening?","Screens","Screens","Water","Walking","Vegetables"),chk("Who should you talk to if fatigue continues?","Your doctor","Your doctor","A pharmacist only","A friend only","Nobody")],"Explain the sleep advice to a partner."),
)

can_do = [
 dict(text="Understand a short description of a symptom and its duration.", mode="Reception", skills=["Listening"]),
 dict(text="Understand simple advice on a health notice or medicine label.", mode="Reception", skills=["Meaning"]),
 dict(text="Describe symptoms and ask for an appointment.", mode="Production", skills=["Production"]),
 dict(text="Give simple advice about medicine or healthy habits.", mode="Production", skills=["Production"]),
 dict(text="Write a short health routine or appointment message.", mode="Production", skills=["Production"]),
 dict(text="Explain a medicine instruction or health notice to someone else.", mode="Mediation", skills=["Production"]),
]

spec = dict(
 id=U, level="A2", title="Health, body and appointments",
 description="Describe symptoms, make an appointment, understand medicine instructions and talk about healthy habits.",
 difficulty_band="A2",
 can_do=can_do,
 lessons=[L1s,L2s,L3s,L4s,L5s,L6s],
 inputs=[x["input"] for x in [L1s,L2s,L3s,L4s,L5s,L6s]],
 task=dict(
   title="Appointment request and advice",
   scenario="You feel unwell and need an appointment. Later, a friend asks what the pharmacist said.",
   input_ids=[f"{U}-in-03", f"{U}-in-04"],
   prompt="Écrivez un court message pour demander un rendez-vous et expliquer deux symptômes. Ajoutez deux conseils pour un ami.",
   model="Bonjour, je voudrais un rendez-vous cette semaine. J'ai mal à la gorge et de la fièvre depuis hier. Pour un ami fatigué : il faut dormir sept heures et boire beaucoup d'eau. Merci.",
   rubric=[
     dict(id=f"{U}-task-01-rub-01",text="The appointment request is polite and clear.",guidance="Look for je voudrais and a time."),
     dict(id=f"{U}-task-01-rub-02",text="Two symptoms and a duration are described.",guidance="Check avoir mal à and depuis."),
     dict(id=f"{U}-task-01-rub-03",text="Two pieces of advice are given.",guidance="Look for il faut or the imperative."),
     dict(id=f"{U}-task-01-rub-04",text="The message is checked for clarity.",guidance="Read it aloud and shorten long sentences.")],
   reflection="Which symptom phrase was hardest to use accurately?",
   cumulative_title="Health and habits cumulative check"),
 spirals=[
   dict(id=f"{U}-spiral-01",fromLessonId=f"{U}-l4",toLessonId="a2-u3-l1",itemIds=["a2-u3-l1-ex-mc-01"],note="Recycle shopping vocabulary while buying medicine."),
   dict(id=f"{U}-spiral-02",fromLessonId=f"{U}-l5",toLessonId="a1-u5-l1",itemIds=["a1-u5-l1-ex-mc-01"],note="Recycle daily routine verbs in a health routine.")])

build(spec, os.path.join(os.path.dirname(__file__), "..", "..", "content", "units", U + ".json"))
