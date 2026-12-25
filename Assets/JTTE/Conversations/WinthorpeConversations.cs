using GameModel;
using Flags = GameModel.WinthorpeModel.Flags;
using Items = GameModel.WinthorpeModel.Items;
using Steps = GameModel.WinthorpeModel.Steps;
using StoryEvents = GameModel.WinthorpeModel.StoryEvents;

namespace Conversations {
  /// <summary>
  /// All the dialogue for the Winthorpe beat. Part one is the burning town ("Embers on the Road"); part two is Winthorpe Valley.
  /// Jedburg and Bobbi are reused from the earlier missions. Every NPC's conversation id is what goes in the Inspector's
  /// TalkAuthoring.conversation on that NPC (see Docs/Winthorpe-Valley.md for which NPC is which).
  /// </summary>
  public static class WinthorpeConversations {

    public static class Convos {
      // ---- Embers on the Road ----
      public static readonly ConversationId SmokeSighted = new ConversationId("bobbi_smoke_sighted");
      public static readonly ConversationId GarrickIntro = new ConversationId("garrick_intro");
      public static readonly ConversationId Garrick = new ConversationId("garrick_1");
      public static readonly ConversationId Dilys = new ConversationId("dilys_1");
      public static readonly ConversationId Anselm = new ConversationId("anselm_1");
      public static readonly ConversationId Hollis = new ConversationId("hollis_1");
      public static readonly ConversationId Perrin = new ConversationId("perrin_1");
      public static readonly ConversationId Tamsin = new ConversationId("tamsin_1");
      public static readonly ConversationId Maud = new ConversationId("maud_1");
      public static readonly ConversationId BobbiNotHome = new ConversationId("bobbi_not_home");
      public static readonly ConversationId JedburgLeaveOffer = new ConversationId("jedburg_leave_offer");

      // ---- Winthorpe Valley: the road and part 1.1 ----
      public static readonly ConversationId WinthorpeLore = new ConversationId("bobbi_winthorpe_lore");
      public static readonly ConversationId BobbiArrives = new ConversationId("bobbi_arrives_home");
      public static readonly ConversationId NoticeMarket = new ConversationId("notice_market_row");
      public static readonly ConversationId NoticeSchool = new ConversationId("notice_schoolhouse");
      public static readonly ConversationId NoticeWatchPost = new ConversationId("notice_watch_post");
      public static readonly ConversationId Mugging = new ConversationId("winthorpe_mugging");
      public static readonly ConversationId ThiefCaught = new ConversationId("fenn_caught");

      // ---- parts 1.2 and 1.3 ----
      public static readonly ConversationId Ines = new ConversationId("ines_1");
      public static readonly ConversationId ShelterArrival = new ConversationId("notice_shelter");
      public static readonly ConversationId Sylvester = new ConversationId("sylvester_1");
      public static readonly ConversationId Marta = new ConversationId("marta_1");
      public static readonly ConversationId Tobias = new ConversationId("tobias_1");
      public static readonly ConversationId Wren = new ConversationId("wren_1");
      public static readonly ConversationId Grace = new ConversationId("grace_1");

      // ---- parts 2.1 and 2.2 ----
      public static readonly ConversationId BobbiSquare = new ConversationId("bobbi_square");
      public static readonly ConversationId QuartersArrival = new ConversationId("notice_quarters");
      public static readonly ConversationId Lucille = new ConversationId("lucille_1");
      public static readonly ConversationId BanishLucille = new ConversationId("bobbi_banishes_lucille");
      public static readonly ConversationId GraceProclaimed = new ConversationId("grace_proclaimed");
    }

    public static class Cast {
      public static readonly Speaker Garrick = new Speaker("Garrick");
      public static readonly Speaker Dilys = new Speaker("Dilys");
      public static readonly Speaker Anselm = new Speaker("Anselm");
      public static readonly Speaker Hollis = new Speaker("Hollis");
      public static readonly Speaker Perrin = new Speaker("Perrin");
      public static readonly Speaker Tamsin = new Speaker("Tamsin");
      public static readonly Speaker Maud = new Speaker("Maud");
      public static readonly Speaker Fenn = new Speaker("Fenn");
      public static readonly Speaker Ines = new Speaker("Ines");
      public static readonly Speaker Sylvester = new Speaker("Sylvester");
      public static readonly Speaker Marta = new Speaker("Marta");
      public static readonly Speaker Tobias = new Speaker("Tobias");
      public static readonly Speaker Wren = new Speaker("Wren");
      public static readonly Speaker Grace = new Speaker("Grace");
      public static readonly Speaker Lucille = new Speaker("Lucille");
      public static readonly Speaker Crowd = new Speaker("Crowd");
    }

    static Speaker Bobbi { get { return BouncingBobbiConversations.Cast.Bobbi; } }
    static Speaker Jedburg { get { return SkojoldborgConversations.Cast.Jedburg; } }

    // =========================================================================================================
    // EMBERS ON THE ROAD
    // =========================================================================================================

    /// <summary>Interruption when "Follow the Smoke" becomes Active: Bobbi stops in the road and points.</summary>
    public static ConversationDef SmokeSightedConversation () {
      var bobbi = Bobbi;

      var onward = Line.Of(Speaker.Narrator, "You break into a run, straight toward the smoke.");

      var yes = Line.Of(bobbi, "Yes. Yes, we do. Stay close.");
      yes.GoTo(onward);
      var smart = Line.Of(bobbi, "Probably not. We're doing it anyway. Come on.");
      smart.GoTo(onward);
      var trap = Line.Of(bobbi, "Could be. But that's a lot of effort for a trap. Somebody down there has just lost everything.");
      trap.GoTo(onward);

      var ask = Line.Of(bobbi, "Whatever it is, it's big, and it's not getting smaller.")
        .Option("We have to help.", yes)
        .Option("We just broke out of a prison. Is this smart?", smart)
        .Option("Could it be a trap?", trap);

      var start = Line.Of(Speaker.Narrator, "Bobbi stops in the middle of the road and points. Far ahead, a black-grey column of smoke leans against the sky, thick enough to hide the sun.");
      start.Say(bobbi, "Stop. Look at that. That's not a chimney.")
        .Say(bobbi, "That's a town. And there's nobody between here and there who's going to put it out.")
        .GoTo(ask);

      return new ConversationDef(Convos.SmokeSighted, start);
    }

    /// <summary>Interruption when "Fight the Fire" becomes Active: the reeve names the six places in trouble.</summary>
    public static ConversationDef GarrickIntroConversation () {
      var garrick = Cast.Garrick;

      var split = Line.Of(Bobbi, "You heard him. Shout if you need me, and I'll shout if I need you. Go!");

      var anywhere = Line.Of(garrick, "That's every place I just named, friend. Pick one and run.");
      anywhere.GoTo(split);
      var order = Line.Of(garrick, "People first. Then the animals. Then anything that only burns. And if you hear somebody screaming, go there, whatever I told you.");
      order.GoTo(split);

      var ask = Line.Of(garrick, "I've got every bucket in town, and half the town is out of breath. What can you do?")
        .Option("Where do we start?", order)
        .Option("Whatever you can't cover.", anywhere);

      var start = Line.Of(Speaker.Narrator, "The heat hits like a slammed door. Half the town is passing buckets down a line that is already too short, and the other half is shouting.");
      start.Say(garrick, "Are you hands or are you gawkers? I'm Garrick, the reeve. The fire started in the tannery, and the wind took it from there.")
        .Say(garrick, "The tenement on Cooper's Row. The almshouse. The stable, the flock in the lower pasture, the granary, the mill. Every one of them is in its way.")
        .GoTo(ask);

      return new ConversationDef(Convos.GarrickIntro, start);
    }

    /// <summary>Garrick's own conversation. While the fire burns he hurries you on; once it is out, this is the "Talk to Garrick" step.</summary>
    public static ConversationDef GarrickConversation () {
      var garrick = Cast.Garrick;
      var bobbi = Bobbi;

      var nag = Line.Of(garrick, "Why are you standing here? Somebody is still shouting.");

      var applause = Line.Of(Speaker.Narrator, "Along the street, the townsfolk stop what they're doing and watch you go. Nobody says anything. Then somebody starts to clap.");
      var hearth = Line.Of(garrick, "If you ever come this way again, there's a hearth in this town with your name on it. Several. We'll argue about whose.")
        .Enter(Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Garrick));   // completes "Talk to Garrick"
      hearth.GoTo(applause);

      var bobbiCredit = Line.Of(garrick, "Then you have the reeve's thanks, miss, and the town's.");
      bobbiCredit.Say(bobbi, "I only pointed.")
        .Say(garrick, "It was a very good point.")
        .GoTo(hearth);
      var anyone = Line.Of(garrick, "No. Plenty of people must have walked past that smoke on the road. You didn't.");
      anyone.GoTo(hearth);

      var credit = Line.Of(garrick, "Who do I thank? I'd like to say a name at the next town meeting.")
        .Option("Bobbi saw the smoke first.", bobbiCredit)
        .Option("Anyone would have done it.", anyone);

      var thanks = Line.Of(Speaker.Narrator, "The fire is down to embers. The street is full of people sitting on the cobbles, too tired to cheer.");
      thanks.Say(garrick, "Everyone out. Every soul, the horses, even the goats. Twenty years I've been reeve, and I never saw a town so lucky.")
        .Say(garrick, "The tannery is gone, and Cooper's Row is a shell. Half of us will be sleeping in the church hall for a month. But we're alive, and I'll be damned if I forget who made that so.")
        .GoTo(credit);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.FightFire), thanks)
        .Else(nag);
      return new ConversationDef(Convos.Garrick, route);
    }

    // ---- the six puzzles: each NPC pleads before the puzzle, and says thanks once its step is done ----

    public static ConversationDef DilysConversation () {
      var dilys = Cast.Dilys;
      var bobbi = Bobbi;

      var thanks = Line.Of(dilys, "Pip! Aldis! Oh, thank every star there is. Come here, both of you.");
      thanks.Say(dilys, "Four families lived in that building. I counted them out the door myself. You went in when the stairs were gone, and I have nothing to give you.")
        .Say(bobbi, "You just gave us something. Go and hold your kids.");

      var plan = Line.Of(bobbi, "Every floor is a different way out. We find the ones that aren't on fire.");
      var hurry = Line.Of(dilys, "The one with the green curtain, left of the chimney. Please hurry!");
      hurry.GoTo(plan);
      var low = Line.Of(dilys, "Go, go! Stay low. The smoke is worse than the flames.");
      low.GoTo(plan);

      var ask = Line.Of(dilys, "There are other families up there too. Everyone on the upper floors. Please!")
        .Option("We'll get them out.", low)
        .Option("Which window is theirs?", hurry);

      var plea = Line.Of(Speaker.Narrator, "Smoke pours out of the top floors of the tenement on Cooper's Row. Inside, the stairs are already burning.");
      plea.Say(dilys, "My children are up there! Pip and Aldis, the third floor, back room. The stairs went before I could reach them!")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveTenement), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Dilys, route);
    }

    public static ConversationDef AnselmConversation () {
      var anselm = Cast.Anselm;
      var bobbi = Bobbi;

      var thanks = Line.Of(anselm, "Every bed. I counted twice. I wept a little the second time, so I counted a third.");
      thanks.Say(anselm, "Thirty souls, and somebody's cat. Nobody told me about the cat.");

      var plan = Line.Of(bobbi, "Everyone in order, nobody left behind. We can do that.");
      var left = Line.Of(anselm, "Eleven, I think. Twelve. I lost count in the smoke.");
      left.GoTo(plan);
      var how = Line.Of(anselm, "Get the walkers out first, so they stop clogging the door. Then help me carry.");
      how.GoTo(plan);

      var ask = Line.Of(anselm, "The ones who can walk will follow if someone leads them. The ones who can't, I have to carry. I can't do both!")
        .Option("How many are still inside?", left)
        .Option("Tell us what to do.", how);

      var plea = Line.Of(Speaker.Narrator, "The almshouse is a long, low building with every window glowing orange. Brother Anselm stands on the step with an old man over his shoulder.");
      plea.Say(anselm, "Thirty beds, and half of them can't walk. The fire is in the roof!")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveAlmshouse), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Anselm, route);
    }

    public static ConversationDef HollisConversation () {
      var hollis = Cast.Hollis;
      var bobbi = Bobbi;

      var thanks = Line.Of(hollis, "All of them. Even the stallion. He bit me on the way out, and I've never been so glad to be bitten.");

      var plan = Line.Of(bobbi, "Door by door, then. Nobody gets trampled.");
      var calm = Line.Of(hollis, "Horses smell fear. Talk to them like it's a quiet Sunday and you've brought apples.");
      calm.GoTo(plan);
      var know = Line.Of(hollis, "I know every one of them, and I'll shout what each is afraid of. Just get those doors open!");
      know.GoTo(plan);

      var ask = Line.Of(hollis, "The grey mare is the leader. If she goes, the rest will follow. But the stalls, the latches, the doors, every one opens onto the others!")
        .Option("Stay calm. Talk me through it.", calm)
        .Option("Tell me what they're afraid of.", know);

      var plea = Line.Of(Speaker.Narrator, "From inside the stable comes a sound you will hear in your sleep: horses, screaming.");
      plea.Say(hollis, "I can't get them out! The fire is too close, and they think the stalls are the safest place in the world!")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveStable), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Hollis, route);
    }

    public static ConversationDef PerrinConversation () {
      var perrin = Cast.Perrin;
      var bobbi = Bobbi;

      var thanks = Line.Of(perrin, "Sixty head, and the three goats. The goats will deny they were ever frightened.");

      var plan = Line.Of(bobbi, "Then we steer the lead ewe, and the rest will follow her out.");
      var count = Line.Of(perrin, "Sixty head, and three goats who think they're sheep.");
      count.GoTo(plan);
      var steer = Line.Of(perrin, "Careful, though. She bolts if you crowd her, and the whole flock bolts with her.");
      steer.GoTo(plan);

      var ask = Line.Of(perrin, "The fire's across the only gate. Sheep follow the lead ewe, and the lead ewe has lost her wits!")
        .Option("How many are out there?", count)
        .Option("We'll steer them out.", steer);

      var plea = Line.Of(Speaker.Narrator, "In the lower pasture, a flock of sheep spins in circles against the fence, and a shepherd runs the line waving his hat.");
      plea.Say(perrin, "They're trapped! The flames cut off the gate, and they won't be driven!")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveFlock), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Perrin, route);
    }

    public static ConversationDef TamsinConversation () {
      var tamsin = Cast.Tamsin;
      var bobbi = Bobbi;

      var thanks = Line.Of(tamsin, "It stopped. It reached the gap and just... stopped, like it had run out of ideas. We'll eat this winter.");

      var plan = Line.Of(bobbi, "Careful what you tear down, and don't get stuck on the wrong side of the gap.");
      var wide = Line.Of(tamsin, "Wider than you think. Fire jumps.");
      wide.GoTo(plan);
      var start = Line.Of(tamsin, "At the dry end, where the wind is pushing it. Go!");
      start.GoTo(plan);

      var ask = Line.Of(tamsin, "We can't put it out. But we can starve it. Tear out everything that will burn between the fire and the granary: fences, sheds, haystacks. Cut a gap it can't cross.")
        .Option("How wide a gap?", wide)
        .Option("Where do I start?", start);

      var plea = Line.Of(Speaker.Narrator, "The granary stands at the edge of the fire's path, stone below and timber above. Behind it lies a long field of dry stubble.");
      plea.Say(tamsin, "That's the whole town's winter in there. Grain, seed corn, all of it. If the fire reaches it, nobody here eats until spring.")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveGranary), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Tamsin, route);
    }

    public static ConversationDef MaudConversation () {
      var maud = Cast.Maud;
      var bobbi = Bobbi;

      var thanks = Line.Of(maud, "She's turning. Listen to that. I have never loved a sound so much in my life.");

      var plan = Line.Of(bobbi, "A bucket line. Every piece in the right place, and the water goes where it's needed.");
      var wheel = Line.Of(maud, "Oak, soaked through the heart. If it's wet when the fire gets there, it'll hold.");
      wheel.GoTo(plan);
      var rebuild = Line.Of(maud, "Buckets, barrels, the sluice, it's all in pieces. Put it back together and we've got water on the wheel!");
      rebuild.GoTo(plan);

      var ask = Line.Of(maud, "The river runs right beside the mill, and I can't get one drop of it where it's needed!")
        .Option("We'll rebuild the line.", rebuild)
        .Option("Can the wheel be saved?", wheel);

      var plea = Line.Of(Speaker.Narrator, "The mill wheel is on fire, turning slowly, trailing flame into the river. A woman stands at the water's edge with an empty bucket.");
      plea.Say(maud, "It's the only mill within ten miles! If it goes, every farmer in the district loses their flour.")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.SaveMill), thanks)
        .Else(plea);
      return new ConversationDef(Convos.Maud, route);
    }

    /// <summary>The "Talk to Bobbi" step after the fire. She says she hasn't been home since she left to join the resistance.</summary>
    public static ConversationDef BobbiNotHomeConversation () {
      var bobbi = Bobbi;

      var end = Line.Of(bobbi, "Anyway. Sorry. You didn't ask for my life story. Garrick said something about soup.");

      var joined = Line.Of(bobbi, "Watching that town nearly burn, I kept thinking how easy it is to say 'home will wait.' And how it doesn't, always.");
      joined.GoTo(end);

      var howLong = Line.Of(bobbi, "Three winters. I told myself I'd go back when the war was won.");
      howLong.GoTo(joined);
      var write = Line.Of(bobbi, "Every letter would have been a map. Anyone who read it would know where I was and where I'd come from.");
      write.Say(bobbi, "And, honestly, I was afraid someone would write back.")
        .GoTo(joined);
      var home = Line.Of(bobbi, "Winthorpe Valley. It's... you'd have to see it. It's the strangest, loveliest place in the Kingdom.");
      home.GoTo(joined);

      var ask = Line.Of(bobbi, "I know that walk. It's how you carry someone you've decided to save.")
        .Option("How long has it been?", howLong)
        .Option("Why didn't you write?", write)
        .Option("Where is home?", home);

      var start = Line.Of(Speaker.Narrator, "Bobbi sits on the edge of a cart at the end of the ash, hood down, watching a woman carry a sleeping child up the street. She doesn't look round when you sit beside her.");
      start.Say(bobbi, "I haven't been home since I left to join the resistance.")
        .GoTo(ask);

      return new ConversationDef(Convos.BobbiNotHome, start)
        .Then(Effect.Raise(ConditionTypes.Talk, BouncingBobbiModel.Who.Bobbi));   // completes "Talk to Bobbi" (ignored when that step isn't Active)
    }

    /// <summary>
    /// Interruption when "Talk to Bobbi" completes: Jedburg rides in, sees the fight ahead, and tells everyone to go to the people they love.
    /// The conversation's end raises Leave/winthorpe, which completes "Decide Where to Go" and sets WinthorpeBound.
    /// </summary>
    public static ConversationDef JedburgLeaveOfferConversation () {
      var jed = Jedburg;
      var bobbi = Bobbi;

      var parting = Line.Of(Speaker.Narrator, "Jedburg wheels his horse around. One by one the riders peel away, east, south, over the hills, toward homes you will never see.");
      parting.Say(bobbi, "Winthorpe Valley is this way. Come on, nibling.");

      var bless = Line.Of(jed, "Come back to me, both of you. That's all I ask.");
      bless.Say(bobbi, "We will. Thank you, Jedburg.")
        .GoTo(parting);

      var withBobbi = Line.Of(jed, "Then go with her. She's been gone a long time, and someone should be there when she gets back.");
      withBobbi.GoTo(bless);
      var fight = Line.Of(jed, "I know you would. That's exactly why I'm asking you to go. Take Bobbi home.");
      fight.GoTo(bless);
      var door = Line.Of(jed, "I'm giving you a door to walk through. There's a difference. Take it.");
      door.GoTo(bless);

      var ask = Line.Of(jed, "Is there anyone you need to see before it starts?")
        .Option("Dad's fine. I'd rather go with Bobbi.", withBobbi)
        .Option("I'd rather stay and fight.", fight)
        .Option("Are you sending us away?", door);

      var start = Line.Of(Speaker.Narrator, "Hoofbeats on the road. Jedburg rides in with a handful of the resistance behind him, soot on his coat, and a hard look that softens when he sees you both on your feet.");
      start.Say(jed, "I saw the smoke from the ridge and feared the worst. And here you are, standing, with a whole town behind you.")
        .Say(jed, "Hear me, all of you. The next battle will be the worst yet. I've counted the swords and I've counted the numbers, and I can't make them come out the way I want. Some of us won't walk back from it.")
        .Say(jed, "I won't march anyone into that without letting them say goodbye first. Go home. Go to your village, your family, whoever you love. Come back when you're ready, and not before.")
        .Say(bobbi, "Home.")
        .GoTo(ask);

      return new ConversationDef(Convos.JedburgLeaveOffer, start)
        .Then(Effect.Raise(StoryEvents.Leave, StoryEvents.LeaveForWinthorpe));
    }

    // =========================================================================================================
    // WINTHORPE VALLEY: THE ROAD AND PART 1.1 (look around, the mugging, the chase)
    // =========================================================================================================

    /// <summary>Interruption when "Travel to Winthorpe Valley" becomes Active. Bobbi walks beside you and tells you how the Valley began.</summary>
    public static ConversationDef WinthorpeLoreConversation () {
      var bobbi = Bobbi;

      var fear = Line.Of(bobbi, "Which brings me to the part I'm afraid of. The Valley was built so that nobody would get hurt. I'd like to believe nobody has been.");

      var sovereign = Line.Of(bobbi, "Enough that the Kingdom stopped calling it a hamlet. First it was a municipal small area, a dot on a tax map. Then it grew big enough, and famous enough, that the crown recognized it as a sovereign town.");
      sovereign.Say(bobbi, "Its own charter. Its own laws. Its own Burgomaster. Nobody tells Winthorpe Valley what to do except Winthorpe Valley.")
        .GoTo(fear);

      var few = Line.Of(bobbi, "It is when every one of them can turn lead to gold. Or blow up a barn trying.");
      few.GoTo(sovereign);
      var counting = Line.Of(bobbi, "Well. Counting the cats.");
      counting.GoTo(sovereign);

      var growth = Line.Of(bobbi, "It started with ten people. Then twenty-five. Now it's over three hundred.")
        .Option("Three hundred isn't many.", few)
        .Option("Is that with or without the cats?", counting);

      var migration = Line.Of(bobbi, "Word got out. The great alchemy leaders, the ones with names, began to move there. A trickle at first, then a flood. They call it the Great Migration, and every child in the Valley learns the date.");
      migration.GoTo(growth);

      var worked = Line.Of(bobbi, "Better than he ever dreamed.");
      worked.GoTo(migration);

      var idea = Line.Of(bobbi, "That was the whole idea. A place where alchemy could be as loud and strange as it needed to be, and nobody would get hurt.")
        .Option("Did it work?", worked);

      var purpose = Line.Of(bobbi, "So he bought a valley nobody wanted, a long way from anyone, and told every alchemist he knew they were welcome. No neighbors to hurt. Nobody to complain about the smell.");
      purpose.GoTo(idea);

      var founder = Line.Of(bobbi, "Theodore Winthorpe. Many generations ago. He was an alchemist, a good one, and he kept blowing up his neighbors' barns.");
      founder.GoTo(purpose);

      var tell = Line.Of(bobbi, "Then listen. It might keep my mind off it.");
      tell.GoTo(founder);
      var yes = Line.Of(bobbi, "Good. Because I'm going to tell you anyway.");
      yes.GoTo(founder);

      var ask = Line.Of(bobbi, "Did I ever tell you who founded my hometown?")
        .Option("No. Tell me.", yes)
        .Option("Is this to take your mind off it?", tell);

      var start = Line.Of(Speaker.Narrator, "The road to Winthorpe Valley winds through river country. Bobbi has been quiet for a mile. Then she starts talking all at once.");
      start.GoTo(ask);

      return new ConversationDef(Convos.WinthorpeLore, start);
    }

    /// <summary>Interruption when you reach the Valley. Bobbi splits off to knock on a door, and tells you where to find her.</summary>
    public static ConversationDef BobbiArrivesConversation () {
      var bobbi = Bobbi;

      var goes = Line.Of(Speaker.Narrator, "She pulls her hood up and goes down the hill without looking back.");

      var alone = Line.Of(bobbi, "No. This one I do alone.");
      alone.GoTo(goes);
      var honest = Line.Of(bobbi, "I'm not sure I want to. But thank you.");
      honest.GoTo(goes);

      var ask = Line.Of(bobbi, "Look around. Get a feel for the place. I need to knock on a door on Alder Row, and then I'll find you at the Founder's Fountain, in the square.")
        .Option("Want me to come with you?", alone)
        .Option("Take your time.", honest);

      var start = Line.Of(Speaker.Narrator, "The road tops a ridge, and Winthorpe Valley opens below you: green hills, a silver river, a hundred chimneys. Most of them are cold.");
      start.Say(bobbi, "It's quieter than I remember.")
        .Say(bobbi, "It used to smell like a burning rainbow. Copper-green from the dye works, violet off Ashgate Row. You could tell what kind of day it was by the color of the sky. Today it's just... sky.")
        .GoTo(ask);

      return new ConversationDef(Convos.BobbiArrives, start);
    }

    /// <summary>Voice-only interruption when you walk onto Market Row.</summary>
    public static ConversationDef NoticeMarketConversation () {
      var start = Line.Of(Speaker.Narrator, "Half the stalls on Market Row are shuttered. The ones still open sell the same three things: turnips, string, and a pale pink tonic in dusty bottles with a smiling woman on the label.");
      start.Say(Speaker.Narrator, "A notice is nailed to the pump: EMERGENCY LEVY IN EFFECT. BY ORDER OF THE BURGOMASTER. Under it, someone has scratched 'NO END DATE.'");
      return new ConversationDef(Convos.NoticeMarket, start);
    }

    /// <summary>Voice-only interruption when you reach the Schoolhouse.</summary>
    public static ConversationDef NoticeSchoolConversation () {
      var start = Line.Of(Speaker.Narrator, "The Winthorpe Schoolhouse has a tarpaulin where its roof should be. A hand-painted sign hangs on the door: CLASSES MOVED. WILL RESUME WHEN FUNDING ALLOWS.");
      start.Say(Speaker.Narrator, "Someone has crossed out WHEN and written IF.");
      return new ConversationDef(Convos.NoticeSchool, start);
    }

    /// <summary>Voice-only interruption when you reach the Watch post.</summary>
    public static ConversationDef NoticeWatchPostConversation () {
      var start = Line.Of(Speaker.Narrator, "The Watch post on Lantern Street is locked and dark, a dead lantern hanging over the door.");
      start.Say(Speaker.Narrator, "Underneath, in chalk gone grey with rain: WE WERE NOT PAID. T.");
      return new ConversationDef(Convos.NoticeWatchPost, start);
    }

    /// <summary>
    /// Interruption when all three places have been seen: an old man is mugged in front of you. Sylvester and the thief should spawn
    /// somewhere ahead of the player. When this ends, "Catch the Thief" is Active.
    /// </summary>
    public static ConversationDef MuggingConversation () {
      var syl = Cast.Sylvester;

      var run = Line.Of(Speaker.Narrator, "The thief is already round the corner. You run after him.");

      var hurt = Line.Of(syl, "Don't mind me. I've fallen on harder things. Go! Go!");
      hurt.GoTo(run);
      var chase = Line.Of(Speaker.Narrator, "You leave him where he is. Behind you, he is still shouting.");
      chase.GoTo(run);

      var cry = Line.Of(syl, "My bag! Thief! Somebody, please, that's everything I have left!")
        .Option("Are you hurt?", hurt)
        .Option("Stay there. I'll get it back!", chase);

      var start = Line.Of(Speaker.Narrator, "Ahead of you, an old man picks his way along the street with a battered leather satchel clutched to his chest.");
      start.Say(Speaker.Narrator, "Quick footsteps come up behind him. A hooded figure slams into him, wrenches the bag out of his arms, and runs. The old man goes down hard on the cobbles.")
        .GoTo(cry);

      return new ConversationDef(Convos.Mugging, start);
    }

    /// <summary>Interruption when the thief is caught. He hands over the bag (Give raises the Collect event for "Recover the Bag").</summary>
    public static ConversationDef ThiefCaughtConversation () {
      var fenn = Cast.Fenn;

      var gone = Line.Of(Speaker.Narrator, "Fenn scrambles backward on his hands, then gets up and runs. You let him go.");
      var tag = Line.Of(Speaker.Narrator, "A leather tag hangs from the satchel's strap: SYLVESTER, 4 COBBLER'S ROW.");
      gone.GoTo(tag);

      var begs = Line.Of(fenn, "Please. I'm sorry. Let me go.");
      begs.GoTo(gone);

      var giveBag = Line.Of(Speaker.Narrator, "He presses the satchel into your hands. It's lighter than it should be. Whatever is inside, it isn't money.")
        // Give only fills the bag; it doesn't tell the quests. Raising Collect is what completes "Recover the Bag".
        .Enter(Effect.Give(Items.sylvestersBag), Effect.Raise(ConditionTypes.Collect, Items.sylvestersBag.Id));
      giveBag.GoTo(begs);

      var hand = Line.Of(fenn, "Here. Take it. I couldn't even... there's nothing in it worth stealing.");
      hand.GoTo(giveBag);
      var slow = Line.Of(fenn, "Because he was slow. I'm not proud of it.");
      slow.GoTo(giveBag);
      var family = Line.Of(fenn, "Somewhere you wouldn't want to see. I'm sorry.");
      family.GoTo(giveBag);

      var ask = Line.Of(fenn, "I haven't eaten in two days. My family had a cart. We hauled for the dye works, and then the dye works closed, and then the levy took the cart.")
        .Option("Give me the bag.", hand)
        .Option("Why him?", slow)
        .Option("Where's your family?", family);

      var start = Line.Of(Speaker.Narrator, "You catch him at the end of a dead-end alley, one hand on his collar. Under the hood is a boy of nineteen or so, hollow-cheeked, hands shaking, eyes that don't know where to look.");
      start.Say(fenn, "Please! Please, don't call the Watch!")
        .Say(fenn, "...There is no Watch. I know. I'm sorry. I know.")
        .GoTo(ask);

      return new ConversationDef(Convos.ThiefCaught, start);
    }

    // =========================================================================================================
    // PARTS 1.2 AND 1.3: THE NEIGHBOR AND THE SHELTER
    // =========================================================================================================

    /// <summary>Part 1.2: nobody is at Sylvester's house. A neighbor points you to the shelter.</summary>
    public static ConversationDef InesConversation () {
      var ines = Cast.Ines;

      var again = Line.Of(ines, "Chandler's Row, past the dry fountain. The old Guild hall. Go on, love, you'll smell the soup.");

      var teapot = Line.Of(ines, "Tell him Ines still has his good teapot. He'll know what I mean.")
        .Enter(Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Ines));   // completes "Ask Around for Sylvester"

      var shelter = Line.Of(ines, "He'll be at the shelter on Chandler's Row, if there was a cot for him. Past the dry fountain, in the old Guild hall. You'll smell the soup.");
      shelter.GoTo(teapot);

      var spring = Line.Of(ines, "Oh, that poor old man. He lost the house in the spring. Back levy, on a pension that stopped coming.");
      spring.GoTo(shelter);
      var everyone = Line.Of(ines, "Those who could, left the Valley. Those who couldn't are in the shelter, or sleeping in somebody's barn.");
      everyone.GoTo(shelter);

      var ask = Line.Of(ines, "He's not there, love. Nobody is.")
        .Option("I'm looking for Sylvester. Someone stole his bag.", spring)
        .Option("Where did everyone go?", everyone);

      var start = Line.Of(Speaker.Narrator, "Number 4 Cobbler's Row has its shutters nailed closed and a yellow paper notice peeling off the door. Across the street, a woman leans out of an upstairs window.");
      start.GoTo(ask);

      var route = new Branch()
        .If(Condition.QuestDone(Steps.AskNeighbor), again)
        .Else(start);
      return new ConversationDef(Convos.Ines, route);
    }

    /// <summary>Voice-only interruption when you step into the shelter.</summary>
    public static ConversationDef ShelterArrivalConversation () {
      var start = Line.Of(Speaker.Narrator, "Rows of cots fill what used to be the Alchemists' Guild hall. You can tell by the soot-black rafters and the faded charts of elements still pinned to the walls.");
      start.Say(Speaker.Narrator, "Forty-odd people look up when you walk in. Nobody seems surprised to see a stranger. Nobody seems hopeful, either.");
      return new ConversationDef(Convos.ShelterArrival, start);
    }

    /// <summary>One of the five. Sylvester gets his bag back and hands over the treasury pages.</summary>
    public static ConversationDef SylvesterConversation () {
      var syl = Cast.Sylvester;

      var again = Line.Of(syl, "Look after those pages. I trust you with them more than the people who run this town.");

      var close = Line.Of(syl, "Take them. You have young legs. Show Grace, she's at the back, teaching. Or show anyone who will read.")
        .Enter(Effect.Give(Items.treasuryPages), Effect.SetFlag(Flags.SylvesterHelped),
          Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Sylvester));

      var polite = Line.Of(syl, "That's the word I was too polite to use. I tried to carry them to Grace myself, but my legs, and then the eviction...");
      polite.GoTo(close);
      var someone = Line.Of(syl, "Who? The one person I trusted lost an election by a landslide, and the people who count the votes are the people who sign the checks.");
      someone.GoTo(close);

      var shows = Line.Of(syl, "Money leaving, month after month. The Poor Relief Fund, the Watch payroll, the Schoolhouse account. All of it landing in the same place: a ledger line called Luminous Tonics.")
        .Option("That's embezzlement.", polite)
        .Option("Why didn't you take this to anyone?", someone);

      var habit = Line.Of(syl, "Because somebody should. A clerk who burns the books is no clerk at all.");
      habit.GoTo(shows);

      var copies = Line.Of(syl, "Forty years I kept the treasury books for this town. When Lucille took the chair, she told me to streamline the records. I streamlined nothing. I kept copies.")
        .Option("What do the copies show?", shows)
        .Option("Why keep them?", habit);

      var gets = Line.Of(syl, "Fourteen coins and a heel of bread. They're welcome to those, whoever they are. The papers, though.");
      gets.GoTo(copies);

      var gives = Line.Of(Speaker.Narrator, "You hand over the satchel. He opens it with shaking fingers, counts the coins, and nods as if he already knew the answer.")
        .Enter(Effect.Take(Items.sylvestersBag));
      gives.GoTo(gets);

      var noBag = Line.Of(syl, "You're kind to come and talk to an old man. If you find a satchel, a brown one, with a tag, you'll know whose it is.");

      var hasBag = new Branch()
        .If(Condition.HasItem(Items.sylvestersBag), gives)
        .Else(noBag);

      var start = Line.Of(Speaker.Narrator, "An old man sits at the end of a row of cots, both hands on a cane. His face changes when he sees what you're carrying.");
      start.Say(syl, "That's mine. That's... where did you find it?")
        .GoTo(hasBag);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.SylvesterHelped), again)
        .Else(start);
      return new ConversationDef(Convos.Sylvester, route);
    }

    /// <summary>One of the five. Marta runs the shelter, explains Luminous Tonics, and hands over the invoice.</summary>
    public static ConversationDef MartaConversation () {
      var marta = Cast.Marta;

      var again = Line.Of(marta, "Mind that invoice. It's the only copy I've got, and the cellar has four thousand reasons to remember it.");

      var close = Line.Of(marta, "I kept the invoice. Somebody should have a copy that doesn't have her name on the letterhead. Here.")
        .Enter(Effect.Give(Items.tonicInvoice), Effect.SetFlag(Flags.MartaHelped),
          Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Marta));

      var floors = Line.Of(marta, "Wash the floors with it. It works wonderfully on floors.");
      floors.GoTo(close);
      var holds = Line.Of(marta, "We eat as long as people donate. After that, I don't know. I try not to look that far.");
      holds.GoTo(close);

      var tonic = Line.Of(marta, "Luminous Tonics. Her own company. Pale pink, smells like wet pennies, promises to take ten years off your face. Nobody would buy it. So the town bought four thousand bottles 'for civic use,' to prop up her numbers. They're in my cellar.")
        .Option("What do you do with four thousand bottles of tonic?", floors)
        .Option("Will the shelter be all right?", holds);

      var fund = Line.Of(marta, "That fund fed and housed anyone in the Valley who fell on hard times. Eighteen months ago, the Burgomaster emptied it for 'investment.'")
        .Option("Investment in what?", tonic);

      var start = Line.Of(Speaker.Narrator, "The woman ladling soup at the end of the hall has the strong forearms and tired eyes of someone who hasn't sat down since breakfast.");
      start.Say(marta, "If you want a cot, there isn't one. If you want soup, there's some. If you want to know why I'm cross with the world, sit down. I have all night.")
        .Say(marta, "I'm Marta. This was the Alchemists' Guild hall. The Poor Relief Fund turned it into the shelter. In a town of alchemists, you'd be amazed how many people need a roof each time an experiment goes wrong.")
        .GoTo(fund);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.MartaHelped), again)
        .Else(start);
      return new ConversationDef(Convos.Marta, route);
    }

    /// <summary>One of the five. Tobias, the Watch's last captain: unpaid since winter, and the cells are full of crates.</summary>
    public static ConversationDef TobiasConversation () {
      var tobias = Cast.Tobias;

      var again = Line.Of(tobias, "The Watch will be ready when you call. All of us. Both of us.");

      var close = Line.Of(tobias, "If someone with the town behind them ever asks the Watch to stand, I'll be there. In uniform. Out of it. Doesn't matter.")
        .Enter(Effect.SetFlag(Flags.TobiasHelped), Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Tobias));

      var rough = Line.Of(tobias, "Rough is a strong word. Mostly it's hungry. A hungry town does what hungry people do. The lad who took that old man's bag? I'd have caught him myself, if I had a boot left to run in.");
      rough.GoTo(close);
      var cells = Line.Of(tobias, "Storage. Crates of that blasted tonic, floor to ceiling. There's no room left for criminals.");
      cells.GoTo(close);

      var ask = Line.Of(tobias, "Twelve of us, once. Nobody's seen a day's pay since the winter. Nine quit. Two went to the capital. I stayed because somebody ought to.")
        .Option("Is that why the streets are so rough?", rough)
        .Option("What happened to the cells?", cells);

      var start = Line.Of(Speaker.Narrator, "A broad man in a patched Watch coat is mending a chair leg with a pocketknife. He straightens when you approach, out of habit, as if to salute.");
      start.Say(tobias, "You brought Sylvester's bag back. Word travels fast in a shelter.")
        .Say(tobias, "I'm Tobias. Captain of the Winthorpe Watch. Was. Am. I've stopped being sure.")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.TobiasHelped), again)
        .Else(start);
      return new ConversationDef(Convos.Tobias, route);
    }

    /// <summary>One of the five. Wren, an alchemist priced out of her own craft, hands over the levy decree.</summary>
    public static ConversationDef WrenConversation () {
      var wren = Cast.Wren;

      var again = Line.Of(wren, "I'll be at the fountain when you need me. If it ever runs again, I'm the one who'll fix it.");

      var close = Line.Of(wren, "A fund with one investment, and it smells like wet pennies. Keep the decree. Somebody should read it to her face.")
        .Enter(Effect.Give(Items.levyDecree), Effect.SetFlag(Flags.WrenHelped),
          Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Wren));

      var fundAsk = Line.Of(wren, "Proceeds to the Burgomaster's Enterprise Fund.")
        .Option("What's the Enterprise Fund?", close);

      var read = Line.Of(wren, "They nailed it to every pump in town. I peeled one off, since someone ought to read it properly. Read the last line.")
        .Option("What does the last line say?", fundAsk);

      var leaving = Line.Of(wren, "The capital, mostly. Half my friends are gone. The ones who stayed are alchemists with nothing to be alchemists with.");
      leaving.GoTo(read);
      var joke = Line.Of(wren, "That's the joke, isn't it? Winthorpe Valley was supposed to be the one town where alchemy was safe, loud, and encouraged. Now it's the one place nobody can afford to practice.");
      joke.GoTo(read);

      var ask = Line.Of(wren, "You try making a profit on lead when the Burgomaster wants a third of the gold.")
        .Option("Where is everyone going?", leaving)
        .Option("Isn't this the one place alchemy is welcome?", joke);

      var start = Line.Of(Speaker.Narrator, "A young woman with singed sleeves and ink to the elbows is arranging empty glass vials in a row on a windowsill. Every one of them has been washed.");
      start.Say(wren, "Careful, don't breathe near those. They're empty, but I haven't forgiven them yet.")
        .Say(wren, "I'm Wren. Alchemist, mostly. Apprentice, officially. My master closed the workshop in spring. Guild fees tripled, and then came the Emergency Levy: a cut of every transmutation, a cut of every reagent.")
        .GoTo(ask);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.WrenHelped), again)
        .Else(start);
      return new ConversationDef(Convos.Wren, route);
    }

    /// <summary>
    /// One of the five. Grace, the Superintendent of Education, who ran against Lucille and lost by a landslide.
    /// It reads the same whether or not you already hold Sylvester's pages.
    /// </summary>
    public static ConversationDef GraceConversation () {
      var grace = Cast.Grace;

      var again = Line.Of(grace, "Fifty-six. See? I can still do arithmetic. It's the budget I can't make add up.");

      var close = Line.Of(grace, "Whatever you decide to do with those papers, do it soon. The levy is due again at the end of the month.")
        .Enter(Effect.SetFlag(Flags.GraceHelped), Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Grace));

      var terrible = Line.Of(grace, "I'd be terrible at it. I'd want to fix everything at once.");
      terrible.GoTo(close);
      var find = Line.Of(grace, "Do. And hurry.");
      find.GoTo(close);

      var someone = Line.Of(grace, "This needs someone the people remember. Someone who will say it to her face. I'm a teacher. I have nerve for children.")
        .Option("You should be Burgomaster.", terrible)
        .Option("We'll find someone.", find);

      var loser = Line.Of(grace, "But I can't use it. Not as the woman who lost to her by a landslide. A hungry town doesn't want to hear it from a loser.");
      loser.GoTo(someone);

      // Whether she reads the pages or only hears of them, she ends up here.
      var proof = Line.Of(grace, "I suspected where the money was going for a year. Suspecting is not proof.");
      proof.SayIf(Condition.HasItem(Items.treasuryPages), grace, "Those pages. Is that Sylvester's handwriting? Show me.")
        .SayIf(Condition.HasItem(Items.treasuryPages), Speaker.Narrator, "She reads, and the color leaves her face.")
        .SayIf(Condition.HasItem(Items.treasuryPages), grace, "This is worse than I thought. This is so much worse than I thought.")
        .SayIf(!Condition.HasItem(Items.treasuryPages), grace, "Sylvester says he kept copies of the treasury books. If they're real, they're everything I never had.")
        .GoTo(loser);

      var promises = Line.Of(grace, "They voted for what she promised. A tax holiday, free tonics, no school fees. The levy arrived the week the votes were counted.");
      promises.GoTo(proof);
      var why = Line.Of(grace, "Because the Poor Relief Fund had stopped adding up, and nobody listened to the Superintendent. I thought I'd be louder as Burgomaster.");
      why.GoTo(proof);

      var election = Line.Of(grace, "I ran against her last year. I lost by a landslide.")
        .Option("People voted for her?", promises)
        .Option("Why did you run?", why);

      var start = Line.Of(Speaker.Narrator, "At the far end of the hall, a dozen children sit cross-legged on the floor around a woman writing sums on the back of an old periodic chart.");
      start.Say(grace, "Seven times eight, Pell? Close enough. Fifty-six. Break time, everyone, and no climbing the rafters.")
        .Say(Speaker.Narrator, "The children scatter. The woman turns to you, wiping chalk from her hands.")
        .Say(grace, "I'm Grace. Superintendent of Education, for as long as the office has a budget, which I'm told is never again.")
        .GoTo(election);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.GraceHelped), again)
        .Else(start);
      return new ConversationDef(Convos.Grace, route);
    }

    // =========================================================================================================
    // PART 2.1: BOBBI, THE QUARTERS, LUCILLE
    // =========================================================================================================

    /// <summary>
    /// The "Meet Bobbi" step at the Founder's Fountain. The player explains how the Valley is doing: four topics, in any order.
    /// When all four are covered she is ready to go up the hill.
    /// </summary>
    public static ConversationDef BobbiSquareConversation () {
      var bobbi = Bobbi;

      // ---- the end: she's ready to go up the hill ----
      var finale = Line.Of(bobbi, "Then she can explain it to my face. Come on.")
        .Enter(Effect.Raise(ConditionTypes.Talk, BouncingBobbiModel.Who.Bobbi));   // completes "Meet Bobbi at the Fountain"

      var careful = Line.Of(bobbi, "She's the law because nobody has stopped her. But careful, yes. We take everything we've got.");
      careful.GoTo(finale);

      var go = Line.Of(bobbi, "The Quarters are at the top of the hill. I'm told it's all fresh paint and fountains that work.")
        .Option("Let's go.", finale)
        .Option("She's the law here. We should be careful.", careful);

      var summary = Line.Of(bobbi, "So she emptied the Poor Relief Fund, stopped paying the Watch, taxed the alchemists out of their own town, closed the schools, and won an election to keep doing it.");
      summary.Say(bobbi, "All for a tonic that nobody wants.")
        .SayIf(Condition.HasItem(Items.treasuryPages) & Condition.HasItem(Items.levyDecree) & Condition.HasItem(Items.tonicInvoice),
          bobbi, "You've got the pages, the decree, and the invoice? Good. We're not walking in there with only anger.")
        .GoTo(go);

      // ---- the four topics, answered in any order ----
      var hubBranch = new Branch();

      var shelterReply = Line.Of(bobbi, "Gone. The Poor Relief Fund was the one thing in Winthorpe nobody ever argued about.");
      shelterReply.GoTo(hubBranch);
      var watchReply = Line.Of(bobbi, "Tobias used to let me ride on the Watch cart. And now he's a man alone with a pocketknife, mending chairs.");
      watchReply.GoTo(hubBranch);
      var alchemistsReply = Line.Of(bobbi, "A levy. On alchemists. In Winthorpe Valley. That's like taxing a river for being wet.");
      alchemistsReply.GoTo(hubBranch);
      var electionReply = Line.Of(bobbi, "Grace ran? Good. She would. And she lost, because everyone wanted to believe a smiling woman holding a tax holiday.");
      electionReply.GoTo(hubBranch);

      var hub = Line.Of(bobbi, "Start at the beginning. What did you find?")
        .OptionIf(!Condition.HasFlag(Flags.ExplainedShelter), "The shelter is full, and the Poor Relief Fund is gone.", shelterReply, Effect.SetFlag(Flags.ExplainedShelter))
        .OptionIf(!Condition.HasFlag(Flags.ExplainedWatch), "The Watch hasn't been paid since winter.", watchReply, Effect.SetFlag(Flags.ExplainedWatch))
        .OptionIf(!Condition.HasFlag(Flags.ExplainedAlchemists), "The alchemists are leaving. A new levy is crushing them.", alchemistsReply, Effect.SetFlag(Flags.ExplainedAlchemists))
        .OptionIf(!Condition.HasFlag(Flags.ExplainedElection), "Grace lost the election. The tax holiday ended the week after.", electionReply, Effect.SetFlag(Flags.ExplainedElection));

      hubBranch
        .If(Condition.HasFlag(Flags.ExplainedShelter) & Condition.HasFlag(Flags.ExplainedWatch)
          & Condition.HasFlag(Flags.ExplainedAlchemists) & Condition.HasFlag(Flags.ExplainedElection), summary)
        .Else(hub);

      var start = Line.Of(Speaker.Narrator, "Bobbi is sitting on the rim of the Founder's Fountain. It's dry and cracked, with a hole where the water should come out. Her eyes are red.");
      start.Say(bobbi, "I knocked. Nobody answered. The house is boarded up, with a levy notice on the door four months old.")
        .Say(bobbi, "I don't know where they went. Nobody on Alder Row would tell me. They were frightened.")
        .Say(bobbi, "I don't want to be the only one who doesn't know what happened here. Tell me everything.")
        .GoTo(hubBranch);

      return new ConversationDef(Convos.BobbiSquare, start);
    }

    /// <summary>Voice-only interruption when you reach the top of the hill.</summary>
    public static ConversationDef QuartersArrivalConversation () {
      var start = Line.Of(Speaker.Narrator, "The Burgomaster's Quarters crown the hill: fresh paint, banners, every window lit, a fountain in the courtyard that actually works.");
      start.Say(Speaker.Narrator, "Crates are stacked to the eaves by the gate. Each bears a woman's smiling face and a slogan: LUMINOUS TONICS. LOOK AS RADIANT AS YOU FEEL.")
        .Say(Bobbi, "Fresh paint. In this town.");
      return new ConversationDef(Convos.QuartersArrival, start);
    }

    /// <summary>
    /// The confrontation (the "Confront Lucille" step). She denies everything. The player lays the three papers in front of her,
    /// in any order, and she breaks once all three are down. A paper the player no longer holds is skipped, so nothing can get stuck.
    /// </summary>
    public static ConversationDef LucilleConversation () {
      var lucille = Cast.Lucille;
      var bobbi = Bobbi;

      // ---- after all three papers: she breaks ----
      var leave = Line.Of(bobbi, "Then let's ask the Valley.")
        .Enter(Effect.Raise(ConditionTypes.Talk, WinthorpeModel.Who.Lucille));   // completes "Confront Lucille"

      var law = Line.Of(lucille, "...You can't prove that to anyone who matters. I am the law in this Valley.");
      law.GoTo(leave);

      var noOrder = Line.Of(bobbi, "There was no capital order, Lucille. There never was.");
      noOrder.GoTo(law);

      var hurt = Line.Of(lucille, "The Valley was built so experiments wouldn't hurt anyone. I assumed that included me.");
      hurt.GoTo(noOrder);
      var callous = Line.Of(lucille, "People always sleep somewhere.");
      callous.GoTo(noOrder);

      var plea = Line.Of(lucille, "One more quarter. One more shipment. The capital would have come around. I only needed a little more.")
        .Option("People are sleeping on cots because of you.", callous)
        .Option("Did you ever think about who it would hurt?", hurt);

      var crack = Line.Of(Speaker.Narrator, "Lucille looks at the three papers laid side by side on her desk, and something in her face gives way.");
      crack.Say(lucille, "Nobody understands the tonic. Beauty takes time!")
        .GoTo(plea);

      // ---- the hub: each paper in any order ----
      var hubBranch = new Branch();

      var pagesReply = Line.Of(Speaker.Narrator, "You lay Sylvester's pages on her desk.");
      pagesReply.Say(lucille, "Internal records. Stolen, I imagine. Old Sylvester never could let things go.")
        .Say(bobbi, "They show the Poor Relief Fund and the Watch payroll draining into one account. Luminous Tonics.")
        .Say(lucille, "Seed funding. Every great enterprise needs it.")
        .Say(bobbi, "Seed funding from the poor box?")
        .Say(lucille, "Visionaries don't have the luxury of thinking small.")
        .GoTo(hubBranch);

      var decreeReply = Line.Of(Speaker.Narrator, "You set the Emergency Levy Decree beside the pages.");
      decreeReply.Say(lucille, "A lawful levy, enacted in a time of crisis.")
        .Say(bobbi, "What crisis?")
        .Say(lucille, "A fiscal one.")
        .Say(bobbi, "The last line says the proceeds go to the Burgomaster's Enterprise Fund.")
        .Say(lucille, "A fund for the Valley's future!")
        .Say(bobbi, "A fund with one investment.")
        .Say(lucille, "...A very promising investment.")
        .GoTo(hubBranch);

      var invoiceReply = Line.Of(Speaker.Narrator, "Last, you put down the invoice from the shelter's cellar.");
      invoiceReply.Say(lucille, "The town purchased civic wellness supplies. It's all quite above board.")
        .Say(bobbi, "Four thousand bottles. From your own company. At three times the price you charge in the capital.")
        .Say(lucille, "A bulk surcharge.")
        .Say(bobbi, "You don't sell in the capital, do you? Nobody there will stock it.")
        .Say(lucille, "They will! They would have!")
        .GoTo(hubBranch);

      var hub = Line.Of(lucille, "Well? The clock is moving. Say what you came to say.")
        .OptionIf(Condition.HasItem(Items.treasuryPages) & !Condition.HasFlag(Flags.PresentedPages),
          "Show her the treasury pages.", pagesReply, Effect.SetFlag(Flags.PresentedPages))
        .OptionIf(Condition.HasItem(Items.levyDecree) & !Condition.HasFlag(Flags.PresentedDecree),
          "Show her the levy decree.", decreeReply, Effect.SetFlag(Flags.PresentedDecree))
        .OptionIf(Condition.HasItem(Items.tonicInvoice) & !Condition.HasFlag(Flags.PresentedInvoice),
          "Show her the tonic invoice.", invoiceReply, Effect.SetFlag(Flags.PresentedInvoice));

      // Done with a paper when it has been shown, or when the player doesn't hold it (so a missing paper can't strand the talk).
      var allShown = (Condition.HasFlag(Flags.PresentedPages) | !Condition.HasItem(Items.treasuryPages))
        & (Condition.HasFlag(Flags.PresentedDecree) | !Condition.HasItem(Items.levyDecree))
        & (Condition.HasFlag(Flags.PresentedInvoice) | !Condition.HasItem(Items.tonicInvoice));

      hubBranch.If(allShown, crack).Else(hub);

      // ---- the opening ----
      var start = Line.Of(Speaker.Narrator, "Lucille's study is papered with maps of the Kingdom. A great many pins mark where Luminous Tonics is sold. Almost every one of them is inside Winthorpe Valley.");
      start.Say(lucille, "I don't recall scheduling anything. If this is about the Autumn Radiance launch, the answer is yes, there will be a launch.")
        .Say(bobbi, "Hello, Burgomaster.")
        .Say(lucille, "Do I know you?")
        .Say(bobbi, "You would, if you'd ever walked Alder Row.")
        .Say(lucille, "I don't walk Alder Row. I'm told it smells.")
        .GoTo(hubBranch);

      return new ConversationDef(Convos.Lucille, start);
    }

    // =========================================================================================================
    // PART 2.2: THE BANISHMENT AND THE NEW BURGOMASTER
    // =========================================================================================================

    /// <summary>
    /// Interruption when "Confront Lucille" completes. The doors open on the whole shelter, the Watch and the alchemists.
    /// Ends by raising Verdict/lucille_banished.
    /// </summary>
    public static ConversationDef BanishLucilleConversation () {
      var bobbi = Bobbi;
      var lucille = Cast.Lucille;
      var tobias = Cast.Tobias;
      var crowd = Cast.Crowd;

      var goes = Line.Of(Speaker.Narrator, "Tobias and two of his old watchmen walk Lucille down the hill toward the east gate. She does not look back. Her crates follow behind her in a cart, every one of them still smiling.");

      var laugh = Line.Of(Speaker.Narrator, "The laughter that goes through the crowd is the first you've heard in the Valley. It starts small, and it doesn't stop.");
      laugh.GoTo(goes);

      var tonics = Line.Of(lucille, "My tonics!");
      tonics.Say(bobbi, "Take the tonics. Take all four thousand bottles. We've been washing floors with them.")
        .GoTo(laugh);

      var start = Line.Of(Speaker.Narrator, "The doors of the Quarters open onto a hill full of people. The shelter has emptied. Tobias stands at the front in his faded Watch coat, with Wren and a dozen alchemists at his shoulder. Marta, Sylvester, and Grace with her schoolchildren stand behind them. Word travels fast in a small town.");
      start.Say(crowd, "Is it true?")
        .Say(tobias, "It's true. I read the pages myself.")
        .Say(lucille, "This is trespass! Captain Tobias, arrest these people at once!")
        .Say(tobias, "With what pay, Burgomaster? The Watch doesn't answer to someone who stopped paying it.")
        .Say(lucille, "You can't do this. I was elected. By a landslide!")
        .Say(bobbi, "You were. And the people who elected you have been sleeping on cots for a year.")
        .Say(bobbi, "Winthorpe Valley is a sovereign town. Theodore Winthorpe built it so that nobody would be hurt, and you've hurt everyone in it. So hear it from the Valley.")
        .Say(bobbi, "Lucille, Burgomaster of Winthorpe Valley, by the voice of this town you are banished. Take what you can carry. Be gone by nightfall.")
        .GoTo(tonics);

      return new ConversationDef(Convos.BanishLucille, start)
        .Then(Effect.Raise(StoryEvents.Verdict, StoryEvents.LucilleBanished));
    }

    /// <summary>
    /// Interruption when the banishment ends. The Valley is asked who it wants, and chooses Grace. The player hands her the evidence.
    /// Ends by raising Verdict/grace_proclaimed.
    /// </summary>
    public static ConversationDef GraceProclaimedConversation () {
      var bobbi = Bobbi;
      var grace = Cast.Grace;
      var crowd = Cast.Crowd;
      var syl = Cast.Sylvester;

      var last = Line.Of(Speaker.Narrator, "Bobbi watches the crowd with a look you've never seen on her before. She looks like someone who is, at last, home.");

      var promise = Line.Of(grace, "I owe you both more than I can say. When the resistance needs the Valley, the Valley will remember who stood up for it.");
      promise.Say(bobbi, "Careful. Jedburg will hold you to that.")
        .GoTo(last);

      var cheer = Line.Of(Speaker.Narrator, "The cheering rises again, and this time it doesn't fall. Generations of alchemists never made a louder noise in this square.");
      cheer.GoTo(promise);

      var keep = Line.Of(grace, "The Valley will keep these. Never again will anyone in this town be able to say it didn't happen.");
      keep.GoTo(cheer);

      var hand = Line.Of(Speaker.Narrator, "You hand Grace the pages, the decree, and the invoice. She holds them as though they weigh more than paper.")
        .Enter(Effect.Take(Items.treasuryPages), Effect.Take(Items.levyDecree), Effect.Take(Items.tonicInvoice));
      hand.GoTo(keep);

      var roof = Line.Of(grace, "All right. First order of business: the schoolhouse roof.");
      roof.Say(crowd, "GRACE! GRACE! GRACE!")
        .GoTo(hand);

      var chose = Line.Of(grace, "...They did, didn't they.");
      chose.GoTo(roof);
      var fix = Line.Of(grace, "I was going to start there, as it happens.");
      fix.GoTo(roof);

      var terrible = Line.Of(bobbi, "Then fix it all at once. We'll help.")
        .Option("The Valley chose you.", chose)
        .Option("Fix the roof first.", fix);

      var start = Line.Of(Speaker.Narrator, "By evening the square is full. Wren has coaxed the Founder's Fountain back to life with a vial that smells like lightning. It sputters, coughs, and then runs.");
      start.Say(bobbi, "Winthorpe Valley is a sovereign town. That means the people choose. So I won't tell you who your Burgomaster is. I'm going to ask.")
        .Say(bobbi, "Who do you want?")
        .Say(crowd, "Grace!")
        .Say(grace, "Me? I lost the election!")
        .Say(syl, "By a landslide, to a woman now halfway to the border. I say the vote is due a recount.")
        .Say(Speaker.Narrator, "Laughter rolls across the square. Somebody begins to chant.")
        .Say(crowd, "Grace! Grace! Grace!")
        .Say(grace, "I'm a teacher. I'd be terrible at it. I'd want to fix everything at once.")
        .GoTo(terrible);

      return new ConversationDef(Convos.GraceProclaimed, start)
        .Then(Effect.Raise(StoryEvents.Verdict, StoryEvents.GraceProclaimed));
    }
  }
}
