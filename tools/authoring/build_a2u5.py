import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from unit_builder import build
from make_lesson import lesson, vocab as v

U = "a2-u5"

def std(focus_fr, focus_options, focus_answer, focus_explanation, listen_fr, listen_en, listen_options, listen_explanation,
        fill_prompt, fill_fr, fill_options, fill_answer, fill_explanation, wo_prompt, wo_answer, wo_expl,
        tr_fr, tr_en, tr_acceptable, tr_expl, dictation, dict_expl, writing, input, **kw):
    return lesson(
        focus_fr=focus_fr, focus_options=focus_options, focus_answer=focus_answer,
        focus_explanation=focus_explanation, listening_fr=listen_fr, listening=listen_en,
        listen_options=listen_options, listen_explanation=listen_explanation,
        fill_prompt=fill_prompt, fill_fr=fill_fr, fill_options=fill_options,
        fill_answer=fill_answer, fill_explanation=fill_explanation,
        word_order=dict(prompt=wo_prompt, answer=wo_answer, explanation=wo_expl),
        translation=dict(prompt="Translate this French sentence into English.", fr=tr_fr,
                         en=tr_en, acceptable=tr_acceptable, explanation=tr_expl),
        dictation=dictation, dictation_explanation=dict_expl,
        writing=dict(**writing), input=input, **kw)

L1v = [
 v("métier","job","m","Mon métier est professeur.","My job is teacher."),
 v("ingénieur","engineer","m","Elle est ingénieure.","She is an engineer."),
 v("infirmier","nurse","m","L'infirmier travaille à l'hôpital.","The nurse works at the hospital."),
 v("professeur","teacher","m","Le professeur explique la leçon.","The teacher explains the lesson."),
 v("vendeur","shop assistant","m","Le vendeur est aimable.","The shop assistant is friendly."),
 v("cuisinier","cook","m","Le cuisinier prépare le repas.","The cook prepares the meal."),
 v("avocat","lawyer","m","L'avocat défend son client.","The lawyer defends his client."),
 v("comptable","accountant","f","La comptable vérifie les chiffres.","The accountant checks the figures."),
 v("facteur","postman","m","Le facteur apporte une lettre.","The postman brings a letter."),
 v("pompier","firefighter","m","Le pompier est courageux.","The firefighter is brave."),
 v("journaliste","journalist","m","La journaliste pose une question.","The journalist asks a question."),
 v("agriculteur","farmer","m","L'agriculteur travaille dehors.","The farmer works outside."),
 v("emploi","job","m","Je cherche un emploi.","I am looking for a job."),
 v("entreprise","company","f","L'entreprise est petite.","The company is small."),
 v("bureau","office","m","Elle travaille au bureau.","She works at the office."),
 v("chômeur","unemployed person","m","Il est chômeur depuis un mois.","He has been unemployed for a month."),
]
L2v = [
 v("projet","project","m","Mon projet est de changer de travail.","My plan is to change jobs."),
 v("avenir","future","m","Je pense à l'avenir.","I am thinking about the future."),
 v("intention","intention","f","Mon intention est de continuer.","My intention is to continue."),
 v("espérer","to hope",None,"J'espère trouver un stage.","I hope to find an internship."),
 v("penser","to think",None,"Je pense commencer en janvier.","I think I will start in January."),
 v("vouloir","to want",None,"Je veux apprendre l'informatique.","I want to learn IT."),
 v("aller","to be going",None,"Je vais déménager.","I am going to move."),
 v("bientôt","soon",None,"Je vais bientôt commencer.","I am going to start soon."),
 v("l'année prochaine","next year",None,"L'année prochaine, je ferai une formation.","Next year, I will do a course."),
 v("déménager","to move house",None,"Nous allons déménager en juin.","We are going to move in June."),
 v("commencer","to start",None,"Je vais commencer un nouveau cours.","I am going to start a new course."),
 v("terminer","to finish",None,"Elle va terminer son diplôme.","She is going to finish her degree."),
 v("formation","training course","f","La formation dure six mois.","The course lasts six months."),
 v("stage","internship","m","Je cherche un stage en marketing.","I am looking for a marketing internship."),
 v("diplôme","degree","m","Il prépare un diplôme.","He is preparing a degree."),
 v("réussir","to succeed",None,"J'espère réussir l'examen.","I hope to pass the exam."),
]
L3v = [
 v("université","university","f","Elle étudie à l'université.","She studies at university."),
 v("lycée","secondary school","m","Le lycée est près d'ici.","The secondary school is near here."),
 v("cours","class","m","Le cours commence à neuf heures.","The class starts at nine."),
 v("matière","subject","f","Ma matière préférée est l'histoire.","My favourite subject is history."),
 v("examen","exam","m","L'examen est difficile.","The exam is difficult."),
 v("note","grade","f","J'ai une bonne note.","I have a good grade."),
 v("étudiant","student","m","L'étudiant travaille à la bibliothèque.","The student works at the library."),
 v("bibliothèque","library","f","La bibliothèque est ouverte.","The library is open."),
 v("recherche","research","f","Elle fait des recherches.","She does research."),
 v("mémoire","dissertation","m","Il écrit son mémoire.","He is writing his dissertation."),
 v("licence","bachelor's degree","f","Elle prépare une licence.","She is preparing a bachelor's degree."),
 v("master","master's degree","m","Il suit un master.","He is doing a master's."),
 v("inscription","enrolment","f","L'inscription est en ligne.","Enrolment is online."),
 v("bourse","scholarship","f","Elle demande une bourse.","She is applying for a scholarship."),
 v("apprendre","to learn",None,"J'apprends le français depuis deux ans.","I have been learning French for two years."),
 v("étudier","to study",None,"Nous étudions le soir.","We study in the evening."),
]
L4v = [
 v("entretien","interview","m","J'ai un entretien demain.","I have an interview tomorrow."),
 v("candidat","candidate","m","Le candidat attend dehors.","The candidate is waiting outside."),
 v("recruteur","recruiter","m","Le recruteur pose des questions.","The recruiter asks questions."),
 v("expérience","experience","f","J'ai trois ans d'expérience.","I have three years of experience."),
 v("compétence","skill","f","Cette compétence est utile.","This skill is useful."),
 v("qualité","strength","f","Ma qualité est la patience.","My strength is patience."),
 v("défaut","weakness","m","Mon défaut est l'impatience.","My weakness is impatience."),
 v("motivation","motivation","f","Ma motivation est forte.","My motivation is strong."),
 v("disponible","available",None,"Je suis disponible lundi.","I am available on Monday."),
 v("salaire","salary","m","Le salaire est correct.","The salary is fair."),
 v("horaire","schedule","m","L'horaire est flexible.","The schedule is flexible."),
 v("contrat","contract","m","Le contrat commence en mai.","The contract starts in May."),
 v("question","question","f","Puis-je poser une question ?","May I ask a question?"),
 v("réponse","answer","f","Sa réponse est claire.","Her answer is clear."),
 v("présenter","to introduce",None,"Je vais me présenter.","I am going to introduce myself."),
 v("embaucher","to hire",None,"L'entreprise veut embaucher deux personnes.","The company wants to hire two people."),
]
L5v = [
 v("profil","profile","m","Mon profil est en ligne.","My profile is online."),
 v("réseau","network","m","Je développe mon réseau.","I am building my network."),
 v("CV","CV","m","J'envoie mon CV.","I am sending my CV."),
 v("lettre de motivation","cover letter","f","La lettre de motivation est courte.","The cover letter is short."),
 v("parcours","background","m","Mon parcours est varié.","My background is varied."),
 v("objectif","goal","m","Mon objectif est un poste stable.","My goal is a stable job."),
 v("langue","language","f","Je parle trois langues.","I speak three languages."),
 v("informatique","IT","f","J'ai des compétences en informatique.","I have IT skills."),
 v("équipe","team","f","Je travaille en équipe.","I work in a team."),
 v("autonome","independent",None,"Je suis autonome.","I am independent."),
 v("organisé","organised",None,"Elle est très organisée.","She is very organised."),
 v("contacter","to contact",None,"Vous pouvez me contacter par courriel.","You can contact me by email."),
 v("rejoindre","to join",None,"Je voudrais rejoindre votre équipe.","I would like to join your team."),
 v("opportunité","opportunity","f","Cette opportunité m'intéresse.","This opportunity interests me."),
 v("candidature","application","f","J'envoie ma candidature.","I am sending my application."),
 v("poste","position","m","Le poste est à temps plein.","The position is full-time."),
]
L6v = [
 v("carrière","career","f","Je construis ma carrière.","I am building my career."),
 v("entretien d'embauche","job interview","m","L'entretien d'embauche est important.","The job interview is important."),
 v("plan de carrière","career plan","m","Mon plan de carrière est clair.","My career plan is clear."),
 v("objectif professionnel","professional goal","m","Mon objectif professionnel est de devenir manager.","My professional goal is to become a manager."),
 v("formation continue","continuing education","f","La formation continue est utile.","Continuing education is useful."),
 v("compétence technique","technical skill","f","Cette compétence technique est demandée.","This technical skill is in demand."),
 v("expérience professionnelle","work experience","f","Mon expérience professionnelle est solide.","My work experience is solid."),
 v("recherche d'emploi","job search","f","Ma recherche d'emploi continue.","My job search continues."),
 v("candidater","to apply",None,"Je vais candidater demain.","I am going to apply tomorrow."),
 v("postuler","to apply",None,"Elle postule pour ce poste.","She is applying for this position."),
 v("recruter","to recruit",None,"Ils vont recruter un assistant.","They are going to recruit an assistant."),
 v("se préparer","to prepare oneself",None,"Je me prépare pour l'entretien.","I am preparing for the interview."),
 v("se renseigner","to find out",None,"Je me renseigne sur l'entreprise.","I am finding out about the company."),
 v("progresser","to progress",None,"Je veux progresser dans mon travail.","I want to progress in my work."),
 v("réussir un entretien","to succeed in an interview",None,"Elle a réussi son entretien.","She succeeded in her interview."),
 v("prochaine étape","next step","f","La prochaine étape est la formation.","The next step is the course."),
]

def G(title, explanation, *examples): return dict(title=title, explanation=explanation, examples=list(examples))

common_input = lambda n, title, fr, en, checks, mode="Reading": dict(title=title, mode=mode, fr=fr, en=en, checks=checks, mediation="Explain the key information to a partner in one or two sentences.")

L1 = std(
 focus_fr="métier", focus_options=["job","holiday","street","family"], focus_answer="job", focus_explanation="Un métier is a job or profession.",
 listen_fr="Mon métier est infirmier. Je travaille à l'hôpital.", listen_en="My job is nurse. I work at the hospital.", listen_options=["Mon métier est infirmier. Je travaille à l'hôpital.","Mon métier est cuisinier. Je travaille au restaurant.","Mon métier est facteur. Je travaille dehors.","Mon métier est avocat. Je travaille au bureau."], listen_explanation="You hear métier, infirmier and hôpital.",
 fill_prompt="Complete with the correct form of aller.", fill_fr="Je ___ commencer un nouveau travail.", fill_options=["vais","vas","va","allez"], fill_answer="vais", fill_explanation="Je vais + infinitive expresses a near-future plan.",
 wo_prompt="Put the words in order to say 'I am going to look for a job'.", wo_answer="Je vais chercher un emploi", wo_expl="Je vais + infinitive, then the object.",
 tr_fr="Elle va travailler dans une petite entreprise.", tr_en="She is going to work in a small company.", tr_acceptable=["She is going to work in a small company","She will work in a small company"], tr_expl="Aller + infinitive expresses a plan.",
 dictation="Je vais travailler dans un bureau.", dict_expl="I am going to work in an office.",
 writing=dict(prompt="Write four sentences about the jobs of people in your family. Self-assessment only; no automatic scoring.",checklist=["I named at least three jobs.","I used mon/ma or son/sa correctly.","I checked the verb aller.","I read my sentences aloud."],explanation="Use profession vocabulary and aller + infinitive."),
 input=common_input(1,"Job profiles","Je m'appelle Sami. Je suis ingénieur dans une petite entreprise. Ma sœur est infirmière. Elle travaille à l'hôpital. Mon père est facteur et ma mère est professeure.","Sami is an engineer. His sister is a nurse. His father is a postman and his mother is a teacher.",[dict(prompt="What is Sami's job?",options=["engineer","nurse","postman","teacher"],answer="engineer",explanation="Sami says je suis ingénieur."),dict(prompt="Where does his sister work?",options=["at the hospital","at the office","outside","at school"],answer="at the hospital",explanation="She works at the hospital.")]),
 title="Jobs", topic="Professions and workplaces", summary="Name common jobs and say where people work.", objectives=["Name common jobs.","Use aller + infinitive for plans.","Say where someone works."],
 grammar=[G("Professions and articles","Use un/une before a job, but drop the article after être: Je suis ingénieur. Elle est infirmière.","Je suis professeur.","Elle est avocate.","Il est facteur."),G("Aller + infinitive","Use aller + infinitive for a plan in the near future: Je vais commencer. Nous allons déménager.","Je vais commencer lundi.","Nous allons déménager.","Elle va chercher un emploi.")],
 objective_fr="Nommer des métiers et parler de projets professionnels.", objective="Name jobs and talk about work plans.",
 warmup_fr="Regardez ces mots : métier, ingénieur, infirmier, bureau.", warmup="Look at these words: job, engineer, nurse, office.",
 example_fr="Mon métier est professeur. Je vais commencer dans une nouvelle école.", example="My job is teacher. I am going to start in a new school.",
 practice_fr="Je vais chercher un emploi dans une petite entreprise.", practice="I am going to look for a job in a small company.",
 prompt_fr="Présentez le métier de deux personnes de votre famille.", prompt="Introduce the jobs of two people in your family.",
 recap_fr="Aujourd'hui : les métiers, aller + infinitif et les lieux de travail.", recap="Today: jobs, aller + infinitive and workplaces.",
 section_objective="Meet jobs and talk about future work.", vocab=L1v,
 extra_speaking=[dict(kind="MinimalPair",title="un/une",french="un ingénieur / une ingénieure",guidance="Listen for the article and the final sound.",checklist=["I heard un or une.","I copied the rhythm.","I said the job clearly."]),dict(kind="RhythmGuidance",title="Aller + infinitive rhythm",french="Je vais / cher-cher / un em-ploi.",guidance="Keep the groups short and even.",checklist=["I grouped the words.","I stressed emploi.","I finished the sentence."])]
)

L2 = std(
 focus_fr="projet", focus_options=["project","problem","person","place"], focus_answer="project", focus_explanation="Un projet is a plan or project.",
 listen_fr="L'année prochaine, je vais suivre une formation.", listen_en="Next year, I am going to take a course.", listen_options=["L'année prochaine, je vais suivre une formation.","L'année prochaine, je vais déménager.","L'année prochaine, je vais commencer un stage.","L'année prochaine, je vais terminer mes études."], listen_explanation="You hear l'année prochaine, formation and suivre.",
 fill_prompt="Complete with the correct form of aller.", fill_fr="Nous ___ déménager en juin.", fill_options=["allons","allez","vais","vont"], fill_answer="allons", fill_explanation="Nous allons + infinitive.",
 wo_prompt="Put the words in order to say 'I hope to start a course soon'.", wo_answer="J'espère commencer une formation bientôt", wo_expl="Espérer + infinitive, then the time phrase.",
 tr_fr="Je vais terminer mon stage en juillet.", tr_en="I am going to finish my internship in July.", tr_acceptable=["I am going to finish my internship in July","I will finish my internship in July"], tr_expl="Aller + infinitive expresses a firm plan.",
 dictation="Je vais bientôt commencer une formation.", dict_expl="I am going to start a course soon.",
 writing=dict(prompt="Write a short message about your plans for next year. Self-assessment only; no automatic scoring.",checklist=["I used aller + infinitive.","I included a time phrase.","I gave two plans.","I checked spelling."],explanation="Use futur proche and time markers."),
 input=common_input(2,"A training plan","Mon projet : suivre une formation en informatique. Je vais commencer en janvier. La formation dure six mois. Ensuite, je vais chercher un stage dans une entreprise.","My plan: take an IT course. I am going to start in January. The course lasts six months. Then I am going to look for an internship in a company.",[dict(prompt="When does the course start?",options=["January","June","July","December"],answer="January",explanation="The text says je vais commencer en janvier."),dict(prompt="What does the person want after the course?",options=["an internship","a degree","a holiday","a house"],answer="an internship",explanation="Ensuite, je vais chercher un stage.")]),
 title="Plans", topic="Future plans and intentions", summary="Talk about plans using the near future and time markers.", objectives=["Use aller + infinitive.","Use time markers for future plans.","Describe a training project."],
 grammar=[G("Futur proche","Aller (present) + infinitive expresses a plan: Je vais commencer. Nous allons déménager.","Je vais commencer en janvier.","Nous allons déménager en juin.","Elle va terminer son diplôme."),G("Time markers","Use bientôt, l'année prochaine, en juin, ensuite to place a plan in time.","Je vais bientôt commencer.","L'année prochaine, je vais étudier.","Ensuite, je vais chercher un stage.")],
 objective_fr="Parler de projets avec le futur proche.", objective="Talk about plans with the near future.",
 warmup_fr="Regardez ces mots : projet, avenir, formation, stage.", warmup="Look at these words: project, future, course, internship.",
 example_fr="Mon projet est de suivre une formation. Je vais commencer en janvier.", example="My plan is to take a course. I am going to start in January.",
 practice_fr="Je vais terminer mon stage, puis je vais chercher un emploi.", practice="I am going to finish my internship, then look for a job.",
 prompt_fr="Expliquez deux projets pour l'année prochaine.", prompt="Explain two plans for next year.",
 recap_fr="Aujourd'hui : le futur proche et les indicateurs de temps.", recap="Today: the near future and time markers.",
 section_objective="Talk about future plans and training.", vocab=L2v
)

L3 = std(
 focus_fr="université", focus_options=["university","library","school","office"], focus_answer="university", focus_explanation="Une université is a university.",
 listen_fr="J'étudie à l'université depuis deux ans.", listen_en="I have been studying at university for two years.", listen_options=["J'étudie à l'université depuis deux ans.","Je travaille à l'université depuis deux ans.","J'enseigne à l'université depuis deux ans.","Je cherche l'université depuis deux ans."], listen_explanation="You hear étudier, université and depuis.",
 fill_prompt="Complete with depuis or il y a.", fill_fr="J'apprends le français ___ deux ans.", fill_options=["depuis","il y a","dans","pour"], fill_answer="depuis", fill_explanation="Depuis + duration describes an action that continues.",
 wo_prompt="Put the words in order to say 'She has been studying at university for a year'.", wo_answer="Elle étudie à l'université depuis un an", wo_expl="Depuis + duration goes at the end.",
 tr_fr="Il prépare un master depuis septembre.", tr_en="He has been preparing a master's since September.", tr_acceptable=["He has been preparing a master's since September","He has prepared a master's since September"], tr_expl="Depuis + a point in time marks the start.",
 dictation="Elle étudie à l'université depuis un an.", dict_expl="She has been studying at university for a year.",
 writing=dict(prompt="Write a short paragraph about your studies and how long you have studied. Self-assessment only; no automatic scoring.",checklist=["I named a subject or course.","I used depuis.","I gave a duration.","I checked verb forms."],explanation="Use study vocabulary and depuis."),
 input=common_input(3,"Course information","Le cours d'histoire commence le 5 octobre. Il a lieu le mardi et le jeudi, de 14 h à 16 h. L'inscription est en ligne. Les étudiants peuvent demander une bourse.","The history course starts on 5 October. It takes place on Tuesday and Thursday, from 2 pm to 4 pm. Enrolment is online. Students can apply for a scholarship.",[dict(prompt="When does the course start?",options=["5 October","5 November","14 October","16 October"],answer="5 October",explanation="The text gives 5 octobre."),dict(prompt="How can students enrol?",options=["online","by phone","at the library","in class"],answer="online",explanation="L'inscription est en ligne.")]),
 title="Studies", topic="Courses, degrees and study habits", summary="Talk about studies, courses and how long you have studied.", objectives=["Name courses and qualifications.","Use depuis with a duration.","Describe your study habits."],
 grammar=[G("Depuis + present","Use depuis with the present to say how long an action has continued: J'étudie depuis deux ans.","J'étudie depuis deux ans.","Elle travaille ici depuis janvier.","Nous apprenons depuis un mois."),G("Il y a + duration","Use il y a + duration for a completed action in the past: Il y a deux ans, j'ai commencé.","Il y a deux ans, j'ai commencé.","Il y a un mois, elle est arrivée.","Il y a trois jours, nous avons commencé.")],
 objective_fr="Parler de ses études et de leur durée.", objective="Talk about studies and how long you have studied.",
 warmup_fr="Regardez ces mots : université, cours, examen, bibliothèque.", warmup="Look at these words: university, class, exam, library.",
 example_fr="J'étudie à l'université depuis deux ans. Je prépare une licence.", example="I have been studying at university for two years. I am preparing a bachelor's degree.",
 practice_fr="Elle étudie le soir et elle utilise la bibliothèque.", practice="She studies in the evening and uses the library.",
 prompt_fr="Présentez votre parcours d'études en trois phrases.", prompt="Present your studies in three sentences.",
 recap_fr="Aujourd'hui : les études, depuis et il y a.", recap="Today: studies, depuis and il y a.",
 section_objective="Talk about courses, degrees and study time.", vocab=L3v,
 reading_checks=[dict(prompt="Why does the student visit the library?",passage="La bibliothèque est ouverte jusqu'à vingt heures. Les étudiants peuvent y travailler au calme. Pour emprunter un livre, il faut une carte d'étudiant.",options=["to study quietly","to buy a card","to meet a teacher","to take an exam"],answer="to study quietly",explanation="The text says students can work there quietly."),dict(prompt="What is needed to borrow a book?",passage="La bibliothèque est ouverte jusqu'à vingt heures. Les étudiants peuvent y travailler au calme. Pour emprunter un livre, il faut une carte d'étudiant.",options=["a student card","a password","a teacher","an exam"],answer="a student card",explanation="Il faut une carte d'étudiant.")]
)

L4 = std(
 focus_fr="entretien", focus_options=["interview","meeting","holiday","exam"], focus_answer="interview", focus_explanation="Un entretien is an interview.",
 listen_fr="Le candidat a trois ans d'expérience.", listen_en="The candidate has three years of experience.", listen_options=["Le candidat a trois ans d'expérience.","Le recruteur a trois ans d'expérience.","Le candidat cherche un stage.","Le recruteur cherche un bureau."], listen_explanation="You hear candidat, trois ans and expérience.",
 fill_prompt="Complete the polite question.", fill_fr="Pourriez-vous ___ votre parcours ?", fill_options=["présenter","présente","présentez","présentons"], fill_answer="présenter", fill_explanation="Pourriez-vous + infinitive is a polite request.",
 wo_prompt="Put the words in order to say 'I have three years of experience'.", wo_answer="J'ai trois ans d'expérience", wo_expl="Avoir + duration + de + noun.",
 tr_fr="Je suis disponible à partir de lundi.", tr_en="I am available from Monday.", tr_acceptable=["I am available from Monday","I am available starting Monday"], tr_expl="À partir de marks the start.",
 dictation="Je vais me présenter et parler de mon expérience.", dict_expl="I am going to introduce myself and talk about my experience.",
 writing=dict(prompt="Write four answers for a simple job interview: experience, skills, availability and motivation. Self-assessment only; no automatic scoring.",checklist=["I described my experience.","I named two skills.","I said when I am available.","I explained my motivation."],explanation="Use interview vocabulary and polite forms."),
 input=common_input(4,"Interview notes","Poste : assistant administratif. Le candidat a deux ans d'expérience. Il est organisé et travaille en équipe. Il est disponible en mai. Le salaire est de 2 100 euros par mois.","Position: administrative assistant. The candidate has two years of experience. He is organised and works in a team. He is available in May. The salary is 2,100 euros per month.",[dict(prompt="What is the candidate's experience?",options=["two years","three years","one month","five years"],answer="two years",explanation="The notes say deux ans d'expérience."),dict(prompt="When is the candidate available?",options=["May","March","Monday","June"],answer="May",explanation="Il est disponible en mai.")]),
 title="A simple interview", topic="Job interviews and polite questions", summary="Ask and answer simple interview questions politely.", objectives=["Use polite question forms.","Describe experience and skills.","Talk about availability."],
 grammar=[G("Polite questions","Pourriez-vous + infinitive and puis-je + infinitive make requests more polite.","Pourriez-vous présenter votre parcours ?","Puis-je poser une question ?","Pourriez-vous répéter, s'il vous plaît ?"),G("Availability","Use être disponible + time, and à partir de for a starting point.","Je suis disponible en mai.","Je suis disponible à partir de lundi.","Elle est disponible le matin.")],
 objective_fr="Poser et répondre à des questions d'entretien simples.", objective="Ask and answer simple interview questions.",
 warmup_fr="Regardez ces mots : entretien, candidat, expérience, compétence.", warmup="Look at these words: interview, candidate, experience, skill.",
 example_fr="Bonjour, je m'appelle Lina. J'ai deux ans d'expérience et je suis disponible en mai.", example="Hello, my name is Lina. I have two years of experience and I am available in May.",
 practice_fr="Pourriez-vous parler de votre expérience ? Oui, j'ai travaillé dans une entreprise.", practice="Could you talk about your experience? Yes, I worked in a company.",
 prompt_fr="Jouez un petit entretien : présentez-vous et posez deux questions.", prompt="Role-play a short interview: introduce yourself and ask two questions.",
 recap_fr="Aujourd'hui : l'entretien, les questions polies et la disponibilité.", recap="Today: the interview, polite questions and availability.",
 section_objective="Prepare for a simple job interview.", vocab=L4v,
 dialogue=dict(title="At the interview",fr="Recruteur : Bonjour, asseyez-vous. Pourriez-vous vous présenter ?\nCandidat : Bonjour, je m'appelle Yanis. J'ai deux ans d'expérience dans une petite entreprise.\nRecruteur : Quelles sont vos qualités ?\nCandidat : Je suis organisé et j'aime travailler en équipe.\nRecruteur : Quand êtes-vous disponible ?\nCandidat : Je suis disponible à partir de mai.",en="Recruiter: Hello, please sit down. Could you introduce yourself?\nCandidate: Hello, my name is Yanis. I have two years of experience in a small company.\nRecruiter: What are your strengths?\nCandidate: I am organised and I like working in a team.\nRecruiter: When are you available?\nCandidate: I am available from May."),
 dialogue_completion=dict(prompt="Choose the polite question.",fr="___ vous présenter votre parcours ?",options=["Pourriez","Pouvez","Voulez","Devez"],answer="Pourriez",explanation="Pourriez-vous is the polite conditional form used in this interview context.")
)

L5 = std(
 focus_fr="profil", focus_options=["profile","letter","office","project"], focus_answer="profile", focus_explanation="Un profil is a profile.",
 listen_fr="Je voudrais rejoindre votre équipe.", listen_en="I would like to join your team.", listen_options=["Je voudrais rejoindre votre équipe.","Je voudrais contacter votre équipe.","Je voudrais quitter votre équipe.","Je voudrais présenter votre équipe."], listen_explanation="You hear voudrais, rejoindre and équipe.",
 fill_prompt="Complete with the correct adjective form.", fill_fr="Elle est très ___.", fill_options=["organisée","organisé","organisées","organiser"], fill_answer="organisée", fill_explanation="The adjective agrees with elle: organisée.",
 wo_prompt="Put the words in order to say 'I would like to join your team'.", wo_answer="Je voudrais rejoindre votre équipe", wo_expl="Vouloir in the conditional + infinitive.",
 tr_fr="Mon objectif est de travailler dans une équipe internationale.", tr_en="My goal is to work in an international team.", tr_acceptable=["My goal is to work in an international team","My objective is to work in an international team"], tr_expl="Mon objectif est de + infinitive.",
 dictation="Je parle trois langues et je travaille en équipe.", dict_expl="I speak three languages and I work in a team.",
 writing=dict(prompt="Write a short profile message for a professional network. Self-assessment only; no automatic scoring.",checklist=["I gave my current role.","I named two skills.","I said what I am looking for.","I used a polite closing."],explanation="Use profile vocabulary and a clear structure."),
 input=common_input(5,"Training course page","Formation : communication professionnelle. Durée : huit semaines. Objectif : améliorer les présentations et les courriels. Public : jeunes diplômés. Inscription avant le 15 septembre.","Course: professional communication. Length: eight weeks. Goal: improve presentations and emails. Audience: recent graduates. Enrolment before 15 September.",[dict(prompt="How long is the course?",options=["eight weeks","eight months","two weeks","one year"],answer="eight weeks",explanation="Durée : huit semaines."),dict(prompt="Who is the course for?",options=["recent graduates","children","managers only","teachers"],answer="recent graduates",explanation="Public : jeunes diplômés.")])
,
 title="A profile message", topic="Professional profiles and goals", summary="Write a short professional profile with skills and goals.", objectives=["Describe skills and experience.","Use adjective agreement.","Write a clear profile message."],
 grammar=[G("Adjective agreement","Adjectives agree with the noun: organisé/organisée/organisés/organisées.","Elle est organisée.","Ils sont organisés.","Elles sont autonomes."),G("Goal + infinitive","Use mon objectif est de + infinitive to state a goal.","Mon objectif est de progresser.","Mon but est de rejoindre une équipe.","Je voudrais travailler à l'étranger.")],
 objective_fr="Rédiger un court profil professionnel.", objective="Write a short professional profile.",
 warmup_fr="Regardez ces mots : profil, réseau, compétence, objectif.", warmup="Look at these words: profile, network, skill, goal.",
 example_fr="Je suis assistante et je parle trois langues. Mon objectif est de rejoindre une équipe internationale.", example="I am an assistant and I speak three languages. My goal is to join an international team.",
 practice_fr="Je travaille en équipe, je suis autonome et j'aime apprendre.", practice="I work in a team, I am independent and I like learning.",
 prompt_fr="Rédigez un message de profil de quatre phrases.", prompt="Write a four-sentence profile message.",
 recap_fr="Aujourd'hui : le profil, les compétences et les objectifs.", recap="Today: the profile, skills and goals.",
 section_objective="Write a profile with skills, experience and goals.", vocab=L5v,
 reading=[dict(title="A training course page",fr="Formation : communication professionnelle. Durée : huit semaines. Objectif : améliorer les présentations et les courriels. Public : jeunes diplômés. Inscription avant le 15 septembre. Les participants travaillent en petits groupes et préparent une présentation finale.",en="Course: professional communication. Length: eight weeks. Goal: improve presentations and emails. Audience: recent graduates. Enrolment before 15 September. Participants work in small groups and prepare a final presentation.")],
 reading_checks=[dict(prompt="What do participants prepare?",passage="Formation : communication professionnelle. Durée : huit semaines. Objectif : améliorer les présentations et les courriels. Public : jeunes diplômés. Inscription avant le 15 septembre. Les participants travaillent en petits groupes et préparent une présentation finale.",options=["a final presentation","a written exam","a new office","a language test"],answer="a final presentation",explanation="They prepare a final presentation."),dict(prompt="When is enrolment?",passage="Formation : communication professionnelle. Durée : huit semaines. Objectif : améliorer les présentations et les courriels. Public : jeunes diplômés. Inscription avant le 15 septembre. Les participants travaillent en petits groupes et préparent une présentation finale.",options=["before 15 September","after 15 September","in eight weeks","in May"],answer="before 15 September",explanation="Inscription avant le 15 septembre.")]
)

L6 = std(
 focus_fr="carrière", focus_options=["career","course","contract","colleague"], focus_answer="career", focus_explanation="Une carrière is a career.",
 listen_fr="Je vais me préparer pour mon prochain entretien.", listen_en="I am going to prepare for my next interview.", listen_options=["Je vais me préparer pour mon prochain entretien.","Je vais me renseigner sur mon prochain entretien.","Je vais annuler mon prochain entretien.","Je vais terminer mon prochain entretien."], listen_explanation="You hear préparer, prochain and entretien.",
 fill_prompt="Complete with the correct form of aller.", fill_fr="Ils ___ recruter un assistant.", fill_options=["vont","allez","vais","va"], fill_answer="vont", fill_explanation="Ils vont + infinitive.",
 wo_prompt="Put the words in order to say 'My next step is a training course'.", wo_answer="Ma prochaine étape est une formation", wo_expl="Prochaine agrees with étape.",
 tr_fr="Je vais candidater pour ce poste demain.", tr_en="I am going to apply for this position tomorrow.", tr_acceptable=["I am going to apply for this position tomorrow","I will apply for this position tomorrow"], tr_expl="Candidater pour un poste means apply for a position.",
 dictation="Je veux progresser dans mon travail.", dict_expl="I want to progress in my work.",
 writing=dict(prompt="Write a short career plan: your goal, one skill to improve and your next step. Self-assessment only; no automatic scoring.",checklist=["I stated a goal.","I named a skill.","I described a next step.","I used future forms."],explanation="Use career vocabulary and futur proche."),
 input=common_input(6,"Career plan","Mon objectif professionnel est de devenir responsable d'équipe. Je vais suivre une formation en gestion. Ensuite, je vais candidater pour un poste dans ma société. Je veux progresser étape par étape.","My professional goal is to become a team leader. I am going to take a management course. Then I am going to apply for a position in my company. I want to progress step by step.",[dict(prompt="What is the person's goal?",options=["team leader","teacher","engineer","accountant"],answer="team leader",explanation="Devenir responsable d'équipe."),dict(prompt="What will the person do after the course?",options=["apply for a position","leave the company","start a degree","change country"],answer="apply for a position",explanation="Ensuite, je vais candidater.")]),
 title="Review", topic="Work, study and plans review", summary="Review jobs, studies, interviews and future plans.", objectives=["Review work and study vocabulary.","Use futur proche and depuis.","Present a short career plan."],
 grammar=[G("Futur proche review","Aller + infinitive for plans; use time markers to organize them.","Je vais candidater demain.","Nous allons suivre une formation.","Elle va progresser."),G("Depuis and il y a review","Depuis + present for an ongoing duration; il y a + duration for a past point.","Je travaille ici depuis un an.","Il y a un an, j'ai commencé.","Elle étudie depuis septembre.")],
 objective_fr="Réviser le travail, les études et les projets.", objective="Review work, studies and plans.",
 warmup_fr="Regardez ces mots : carrière, entretien, formation, objectif.", warmup="Look at these words: career, interview, course, goal.",
 example_fr="Mon objectif est de devenir responsable. Je vais suivre une formation et candidater.", example="My goal is to become a manager. I am going to take a course and apply.",
 practice_fr="Je me prépare pour l'entretien et je me renseigne sur l'entreprise.", practice="I am preparing for the interview and finding out about the company.",
 prompt_fr="Présentez votre plan de carrière en cinq phrases.", prompt="Present your career plan in five sentences.",
 recap_fr="Aujourd'hui : révision du travail, des études et des projets.", recap="Today: review of work, studies and plans.",
 section_objective="Review the unit and present a career plan.", vocab=L6v
)

can_do = [
 dict(text="Understand a short job interview and identify experience and availability.",mode="Reception",skills=["Listening"]),
 dict(text="Understand a training-course page and its practical details.",mode="Reception",skills=["Meaning"]),
 dict(text="Talk about future work or study plans with aller + infinitive.",mode="Production",skills=["Production"]),
 dict(text="Describe studies, qualifications and how long you have studied.",mode="Production",skills=["Production"]),
 dict(text="Write a short professional profile with skills and goals.",mode="Production",skills=["Production"]),
 dict(text="Explain a simple career plan and its next step to someone else.",mode="Mediation",skills=["Production"]),
]

spec = dict(id=U, level="A2", title="Work, study and plans", description="Talk about jobs, studies and future plans with confidence.", difficulty_band="A2 developing",
 can_do=can_do, lessons=[L1,L2,L3,L4,L5,L6], inputs=[x["input"] for x in [L1,L2,L3,L4,L5,L6]],
 task=dict(title="Profile and study plan",scenario="You are applying for a short training course and need to present your background and plans.",input_ids=[f"{U}-in-01",f"{U}-in-02"],prompt="Rédigez un court profil : votre situation actuelle, deux compétences et votre projet de formation. Ajoutez une phrase sur votre prochaine étape.",model="Je suis assistant administratif et je travaille dans une petite entreprise. Je suis organisé et je parle deux langues. Je voudrais suivre une formation en communication professionnelle. Ma prochaine étape est de candidater avant septembre.",rubric=[dict(id=f"{U}-task-01-rub-01",text="The profile states the current situation.",guidance="Look for a job or study role."),dict(id=f"{U}-task-01-rub-02",text="The profile names two skills.",guidance="Check adjectives and skills."),dict(id=f"{U}-task-01-rub-03",text="The training plan is clear.",guidance="Look for vouloir, aller + infinitive or a course name."),dict(id=f"{U}-task-01-rub-04",text="The next step is explicit.",guidance="Check prochaine étape or a future action.")],reflection="Which part of your profile was hardest to make specific?",cumulative_title="Work and study cumulative check"),
 spirals=[dict(id=f"{U}-spiral-01",fromLessonId=f"{U}-l1",toLessonId="a1-u4-l1",itemIds=["a1-u4-l1-ex-mc-01"],note="Recycle café and shop vocabulary while talking about service jobs."),dict(id=f"{U}-spiral-02",fromLessonId=f"{U}-l6",toLessonId="a1-u5-l1",itemIds=["a1-u5-l1-ex-mc-01"],note="Recycle daily routine when describing a working day.")])

build(spec, os.path.join(os.path.dirname(__file__), "..", "..", "content", "units", U + ".json"))
