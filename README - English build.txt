RimTalk - Expand Actions (English build)
========================================
The original mod is by Sanguo (Steam Workshop id 3628755033). This is the same mod, fully in English, with a
few fixes so that the actions actually fire from RimTalk's chat, and three safety changes. Use it INSTEAD of the
original: both carry the same mod id, so the game loads only one of them.

Needs: Harmony, RimTalk, RimTalk - Expand Memory. Load order: Harmony ... RimTalk, Expand Memory, this mod.
Works with RimTalk - Chat Orders & Colony Mind (a separate mod) - that one handles orders this mod has no action
tag for (hunting, attacking a named target, taming, building, stopping a job ...).

WHAT THE AI CAN MAKE A PAWN DO
------------------------------
  recruit_agree     a non-colonist joins the colony on the spot
  drop_weapon       drops the equipped weapon (an outsider also flees the map)
  social_dining     eats a meal together with the nearest colonist
  social_relax      takes a break together with the nearest colonist (see "Good to know")
  force_rest        stops the current job and goes to bed
  inspire_fight     gains the "shoot frenzy" inspiration
  inspire_work      gains the "work frenzy" inspiration
  give_item         drops the first item from their inventory
  chop_wood, mine_rock, clean_filth, extinguish_fire, haul_items, repair_building,
  cook_meal, harvest_crops, tend_patient, do_research
                    starts that job on the nearest valid target within 45 tiles

The mod adds an "ExpandActions" entry to RimTalk's prompt preset that tells the AI which tags exist. When a
pawn agrees to do one of these things, the AI ends that pawn's line with <action>chop_wood</action> (inside
RimTalk's JSON "text" value); the mod hides the tag and makes the pawn do it.

WHAT THIS BUILD CHANGES, COMPARED WITH THE ORIGINAL
----------------------------------------------------
  Text
  * All hard-coded Chinese strings translated: mod settings page, debug panel, job-trigger window, the
    right-click "Talk now" entry, floating text, messages, the recruitment letter and log lines.
  * The instruction block given to the AI was rewritten in English. It asks for the tag INSIDE the "text"
    value of RimTalk's JSON. The original asked for it "at the very end of the reply", which does not fit
    RimTalk's JSON output, so the AI simply left the tag out.

  Getting commands to work
  * The "raw payload" fallback is switched off (with it on, a tag could fire a second time on whichever pawn
    happened to speak next).
  * The tag cleaner no longer deletes RimTalk's own {"name": ..., "text": ...} lines from the chat history.
  * <action> name </action> with spaces around the name is accepted.
  * The prompt entry is found by the prefix "ExpandActions", so an entry left by the original build is
    reused instead of a duplicate being added.

  Safety changes (what the original did is in brackets)
  * drop_weapon: anyone in your own faction (colonists, slaves, lodgers) and any prisoner only drops the
    weapon. [The original also put them into "fleeing in panic", which makes them run for the map edge
    and leave the colony. Outsiders - raiders, visitors - still drop the weapon and flee.]
  * chop_wood: only trees grown enough to give wood, and never a bonsai, anima, gauranlen, polux, harbinger
    or cocoa tree. [The original cut whatever tree was nearest - inside a base that is usually a bonsai.]
  * Romance (romance_accept / romance_breakup) is not offered to the AI and does nothing unless a target
    is chosen. [The original made the speaker lovers with whichever colonist stood nearest.] Both still
    work from the debug panel, where you pick speaker and target yourself.

  Also: the job status text of social dining translated; two InteractionDefs (OfferFood, LetsTalkEatTogether)
  got the speech-bubble icon they were missing (the game logged an ArgumentNullException without it).

GOOD TO KNOW
------------
  * The AI can use these tags on its own while pawns chat with each other, not only when you give an order.
    Each family of actions can be switched off in Options > Mod Settings > RimTalk-ExpandActions.
  * The work actions pick the NEAREST target themselves; you cannot point them at a particular thing.
    mine_rock digs the nearest minable rock whether or not it is designated.
  * social_relax gives each pawn the "catharsis" mood bonus and sets the CURRENT HOUR of their schedule to
    Recreation. That schedule change stays until you change it back.
  * recruit_agree recruits instantly, without the usual recruitment chance.
  * "Social Dining: the food is invalid or was destroyed" is the action's own fallback when the meal it chose
    was eaten or moved before the diner got there; harmless.

THE DEBUG PANEL
---------------
Mod Settings > RimTalk-ExpandActions > "Open action debug panel" (in a loaded game).
  Tab 1 shows every AI line the mod saw: the raw text, the tag it found and what happened. Look here first
        if a pawn agrees to something and then does not do it.
  Tab 2 has buttons that run an action IMMEDIATELY on the selected speaker/target - they are real.
In dev mode, the debug-actions menu also lists "RunAllAutomatedActionTests" under RimTalk-ExpandActions.
It runs every action for real on two of your colonists - leave it alone on a colony you care about.

FILES
-----
  About\, 1.6\Assemblies\RimTalk-ExpandActions.dll (used for 1.4, 1.5 and 1.6 - see LoadFolders.xml),
  Defs\, Languages\ChineseSimplified and Languages\English (the original's keyed texts), this read-me.
