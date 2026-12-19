using System;
using Assets.Scripts.Camera;
using Assets.Scripts.Entities;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.System
{
    public static class MissionDebugSkip
    {
        private const int IntroDoneVar = 23;
        private const int FireworksPhaseVar = 26;
        private const int FightStartedVar = 29;
        private const int IntroCameraDoneVar = 30;
        private const float HoldSeconds = 2f;

        private static float _holdUntil = -1f;
        private static Vector3 _holdPlayerPosition;
        private static Vector3 _holdTaurusPosition;
        private static Quaternion _holdRotation;

        public static string SkipCurrentObjective()
        {
            if (MissionObjectives.Ended)
            {
                return "Mission already ended";
            }

            if (!IsT01())
            {
                return "Objective skip is only set up for T01";
            }

            FSMRunner runner = FSMRunner.Instance;
            if (runner == null || runner.FSM == null)
            {
                return "Mission script is not ready";
            }

            int objective = CurrentObjective();
            if (objective < 1)
            {
                return "No objective left to skip";
            }

            switch (objective)
            {
                case 1:
                    return SkipFollowToFireworks(runner.FSM);
                case 2:
                    return SkipFireworks(runner.FSM);
                case 3:
                    return SkipDinerFight(runner.FSM);
                case 4:
                    return SkipFleeingEnemies(runner.FSM);
                default:
                    return "No skip for objective " + objective;
            }
        }

        public static void Tick()
        {
            if (_holdUntil < 0f || Time.unscaledTime > _holdUntil)
            {
                _holdUntil = -1f;
                return;
            }

            FSM fsm = FSMRunner.Instance != null ? FSMRunner.Instance.FSM : null;
            if (fsm == null)
            {
                return;
            }

            PlaceCar(GetCar(fsm, 1), _holdPlayerPosition, _holdRotation);
            PlaceCar(GetCar(fsm, 2), _holdTaurusPosition, _holdRotation);
        }

        private static string SkipFollowToFireworks(FSM fsm)
        {
            EndIntro();
            SetVar(fsm, IntroDoneVar, 1);
            SetVar(fsm, IntroCameraDoneVar, 1);
            SetVar(fsm, FireworksPhaseVar, 1);

            FSMPath fireworksPath = FindPath(fsm, "tofire");
            if (fireworksPath == null || fireworksPath.Nodes.Length == 0)
            {
                return "Fireworks path is missing";
            }

            Vector3 taurusPosition = Grounded(fireworksPath.GetWorldPosition(fireworksPath.Nodes.Length - 1));
            Quaternion rotation = PathFacing(fireworksPath);
            Vector3 playerPosition = taurusPosition - (rotation * Vector3.forward * 14f);
            playerPosition.y = Utils.GroundHeightAtPoint(playerPosition.x, playerPosition.z) + 0.4f;

            PlaceCar(GetCar(fsm, 2), taurusPosition, rotation);
            PlaceCar(GetCar(fsm, 1), playerPosition, rotation);
            BeginHold(playerPosition, taurusPosition, rotation);

            MissionObjectives.Reveal(1);
            MissionObjectives.Succeed(1);
            MissionObjectives.Reveal(2);
            return "Skipped to the fireworks shack";
        }

        private static string SkipFireworks(FSM fsm)
        {
            _holdUntil = -1f;
            WorldEntity fireworks = GetEntity(fsm, 7);
            if (fireworks != null && fireworks.Alive)
            {
                fireworks.ApplyDamage(DamageType.Projectile, Vector3.up, 1000);
            }

            MissionObjectives.Succeed(2);
            return "Fireworks shack destroyed";
        }

        private static string SkipDinerFight(FSM fsm)
        {
            _holdUntil = -1f;
            WorldEntity diner = GetEntity(fsm, 6);
            if (diner == null)
            {
                return "Diner is missing";
            }

            Vector3 dinerPosition = diner.transform.position;
            Quaternion rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            Vector3 taurusPosition = dinerPosition + new Vector3(12f, 0f, -18f);
            Vector3 playerPosition = dinerPosition + new Vector3(-8f, 0f, -22f);
            taurusPosition.y = Utils.GroundHeightAtPoint(taurusPosition.x, taurusPosition.z) + 0.4f;
            playerPosition.y = Utils.GroundHeightAtPoint(playerPosition.x, playerPosition.z) + 0.4f;

            PlaceCar(GetCar(fsm, 2), taurusPosition, rotation);
            PlaceCar(GetCar(fsm, 1), playerPosition, rotation);
            SetVar(fsm, FightStartedVar, 1);
            MissionObjectives.Reveal(3);
            KillOneEnemy(fsm);
            return "Skipped to the diner fight";
        }

        private static string SkipFleeingEnemies(FSM fsm)
        {
            _holdUntil = -1f;
            int killed = 0;
            for (int entityIndex = 3; entityIndex <= 5; entityIndex++)
            {
                Car enemy = GetCar(fsm, entityIndex);
                if (enemy != null && enemy.Alive)
                {
                    enemy.Kill();
                    killed++;
                }
            }

            return killed > 0 ? "Remaining enemies destroyed" : "No enemies left";
        }

        private static void EndIntro()
        {
            int guard = 0;
            while (!CameraManager.Instance.IsMainCameraActive && guard < 8)
            {
                CameraManager.Instance.PopCamera();
                guard++;
            }

            if (RadioManager.Instance != null)
            {
                RadioManager.Instance.Clear();
            }
        }

        private static void BeginHold(Vector3 playerPosition, Vector3 taurusPosition, Quaternion rotation)
        {
            _holdPlayerPosition = playerPosition;
            _holdTaurusPosition = taurusPosition;
            _holdRotation = rotation;
            _holdUntil = Time.unscaledTime + HoldSeconds;
        }

        private static void KillOneEnemy(FSM fsm)
        {
            for (int entityIndex = 3; entityIndex <= 5; entityIndex++)
            {
                Car enemy = GetCar(fsm, entityIndex);
                if (enemy != null && enemy.Alive)
                {
                    enemy.Kill();
                    return;
                }
            }
        }

        private static int CurrentObjective()
        {
            for (int i = 0; i < MissionObjectives.Objectives.Count; i++)
            {
                NptObjective objective = MissionObjectives.Objectives[i];
                if (objective != null && !objective.Succeeded && !objective.Failed)
                {
                    return i + 1;
                }
            }

            return -1;
        }

        private static bool IsT01()
        {
            string levelName = Game.Instance != null ? Game.Instance.LevelName : null;
            return !string.IsNullOrEmpty(levelName) && levelName.ToLowerInvariant().Contains("t01");
        }

        private static void SetVar(FSM fsm, int index, int value)
        {
            if (fsm.Constants == null || index < 0 || index >= fsm.Constants.Length || fsm.Constants[index] == null)
            {
                return;
            }

            fsm.Constants[index].Value = value;
        }

        private static FSMPath FindPath(FSM fsm, string name)
        {
            if (fsm.Paths == null)
            {
                return null;
            }

            for (int i = 0; i < fsm.Paths.Length; i++)
            {
                if (fsm.Paths[i] != null && string.Equals(fsm.Paths[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return fsm.Paths[i];
                }
            }

            return null;
        }

        private static WorldEntity GetEntity(FSM fsm, int index)
        {
            if (fsm.EntityTable == null || index < 0 || index >= fsm.EntityTable.Length)
            {
                return null;
            }

            return fsm.EntityTable[index].WorldEntity;
        }

        private static Car GetCar(FSM fsm, int index)
        {
            WorldEntity entity = GetEntity(fsm, index);
            return entity as Car;
        }

        private static void PlaceCar(Car car, Vector3 position, Quaternion rotation)
        {
            if (car == null || !car.Alive)
            {
                return;
            }

            car.TeleportTo(position, rotation, 0);
        }

        private static Vector3 Grounded(Vector3 position)
        {
            position.y = Utils.GroundHeightAtPoint(position.x, position.z) + 0.4f;
            return position;
        }

        private static Quaternion PathFacing(FSMPath path)
        {
            Vector3 start = path.GetWorldPosition(0);
            Vector3 end = path.GetWorldPosition(path.Nodes.Length - 1);
            Vector3 direction = end - start;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
            {
                return Quaternion.identity;
            }

            return Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }
}
