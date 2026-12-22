using RimTalkExpandActions.Memory.AI;
using RimTalkExpandActions.Patches;
using Verse;

namespace RimTalkExpandActions;

public class RimTalkExpandActionsGameComponent : GameComponent
{
	private int _checkTick;

	public RimTalkExpandActionsGameComponent(Game game)
	{
	}

	private bool _inStartedNewGame;
	private bool _inLoadedGame;

	public override void StartedNewGame()
	{
		if (_inStartedNewGame) return;
		_inStartedNewGame = true;
		try
		{
			base.StartedNewGame();
			JobTriggerPatch.ClearCooldowns();
			SmartPreInjector.EnsureRegistered();
		}
		finally
		{
			_inStartedNewGame = false;
		}
	}

	public override void LoadedGame()
	{
		if (_inLoadedGame) return;
		_inLoadedGame = true;
		try
		{
			base.LoadedGame();
			JobTriggerPatch.ClearCooldowns();
			SmartPreInjector.EnsureRegistered();
		}
		finally
		{
			_inLoadedGame = false;
		}
	}

	private bool _inTick;

	public override void GameComponentTick()
	{
		if (_inTick) return;
		_inTick = true;
		try
		{
			base.GameComponentTick();
			// Drain queued AI actions on the main thread every tick
			RimTalkExpandActions.Memory.AI.MainThreadQueue.Drain();
			_checkTick++;
			if (_checkTick % 60 == 0)
			{
				PendingOrderTracker.TickAll();
			}
			if (_checkTick >= 600)
			{
				_checkTick = 0;
				SmartPreInjector.EnsureRegistered();
			}
		}
		finally
		{
			_inTick = false;
		}
	}
}
