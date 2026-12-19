using System;
using Assets.Scripts.Camera;
using Assets.Scripts.Entities;
using UnityEngine;

namespace Assets.Scripts.System
{
    public class FSMActionDelegator
    {
        private void LogUnhandledEntity(string actionName, int entityIndex, FSMEntity entity, StackMachine machine)
        {
            Debug.LogWarning("FSM action '" + actionName + "' not implemented for entity " + entityIndex + " (" + entity.Value + ") @ " + (machine.IP - 1));
        }

        public int DoAction(string actionName, StackMachine machine, FSMRunner fsmRunner)
        {
            global::System.Collections.Generic.Queue<IntRef> args = machine.ArgumentQueue;
            switch (actionName)
            {
                case "null":
                    // Do nothing?
                    break;
                case "true":
                    return 1;
                case "inc":
                    {
                        IntRef arg = args.Dequeue();
                        ++arg.Value;
                    }
                    break;
                case "dec":
                    {
                        IntRef arg = args.Dequeue();
                        --arg.Value;
                    }
                    break;
                case "set":
                    {
                        IntRef arg = args.Dequeue();
                        IntRef val = args.Dequeue();
                        arg.Value = val.Value;
                    }
                    break;
                case "isGreater":
                {
                        IntRef val = args.Dequeue();
                        IntRef number = args.Dequeue();

                    bool greater = val.Value > number.Value;
                    return greater ? 1 : 0;
                }
                case "isLesser":
                {
                        IntRef val = args.Dequeue();
                        IntRef number = args.Dequeue();

                    bool lesser = val.Value < number.Value;
                    return lesser ? 1 : 0;
                }
                case "isEqual":
                {
                        IntRef val = args.Dequeue();
                        IntRef number = args.Dequeue();

                    bool equal = val.Value == number.Value;
                    return equal ? 1 : 0;
                }
                case "pushCam":
                    CameraManager.Instance.PushCamera();
                    break;
                case "popCam":
                    CameraManager.Instance.PopCamera();
                    break;
                case "timeGreater":
                    IntRef timerNo = args.Dequeue();
                    IntRef seconds = args.Dequeue();

                    float secondsElapsed = Time.time - fsmRunner.Timers[timerNo.Value];
                    return secondsElapsed >= seconds.Value ? 1 : 0;
                case "isKeypress":
                    return Input.GetKeyDown(KeyCode.Space) ? 1 : 0;
                case "camObjDir":
                    {
                        if (CameraManager.Instance.IsMainCameraActive)
                        {
                            break;
                        }

                        var camera = CameraManager.Instance.ActiveCamera;
                        IntRef whichEntity = args.Dequeue();
                        FSMEntity origoEntity = fsmRunner.FSM.EntityTable[whichEntity.Value];
                        GameObject entity = origoEntity.Object;

                        Vector3 relativePos = new Vector3(args.Dequeue().Value, args.Dequeue().Value, args.Dequeue().Value) / 100.0f;

                        int yaw = args.Dequeue().Value;
                        int roll = args.Dequeue().Value;
                        int pitch = args.Dequeue().Value;

                        Vector3 rotation = new Vector3(yaw, pitch, roll) / 100.0f;

                        if (camera == null || entity == null)
                        {
                            break;
                        }

                        Vector3 newPos = entity.transform.position + (entity.transform.rotation * relativePos);

                        if (newPos.y < entity.transform.position.y + 1)
                            newPos.y = entity.transform.position.y + 1;

                        camera.transform.position = newPos;
                        camera.transform.rotation = entity.transform.rotation * Quaternion.Euler(rotation);
                    }
                    break;
                case "camPosObj":
                    {
                        if (CameraManager.Instance.IsMainCameraActive)
                        {
                            break;
                        }

                        var camera = CameraManager.Instance.ActiveCamera;
                        int pathIndex = args.Dequeue().Value;
                        int height = args.Dequeue().Value;
                        int watchTarget = args.Dequeue().Value;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];

                        Vector3 nodePos = path.GetWorldPosition(0);
                        nodePos.y = Utils.GroundHeightAtPoint(nodePos.x, nodePos.z) + height * 0.01f;
                        GameObject entity = fsmRunner.FSM.EntityTable[watchTarget].Object;
                        if (camera == null || entity == null)
                        {
                            break;
                        }

                        camera.transform.position = nodePos;
                        camera.transform.LookAt(entity.transform, Vector3.up);
                    }
                    break;
                case "camObjObj":
                    {
                        if (CameraManager.Instance.IsMainCameraActive)
                        {
                            break;
                        }

                        int objectIndex = args.Dequeue().Value;
                        float xPos = args.Dequeue().Value;
                        float yPos = args.Dequeue().Value;
                        float zPos = args.Dequeue().Value;
                        int watchTarget = args.Dequeue().Value;
                        
                        FSMEntity anchorEntity = fsmRunner.FSM.EntityTable[objectIndex];
                        FSMEntity targetEntity = fsmRunner.FSM.EntityTable[watchTarget];

                        var camera = CameraManager.Instance.ActiveCamera;
                        if (camera == null || anchorEntity.Object == null || targetEntity.Object == null)
                        {
                            break;
                        }

                        camera.transform.SetParent(anchorEntity.Object.transform);
                        camera.transform.localPosition = new Vector3(xPos * 0.01f, zPos * 0.01f, yPos * 0.01f);
                        camera.transform.LookAt(targetEntity.Object.transform, Vector3.up);
                    }
                    break;
                case "camTransObj":
                    {
                        if (CameraManager.Instance.IsMainCameraActive)
                        {
                            break;
                        }
                        
                        var camera = CameraManager.Instance.ActiveCamera;
                        int pathIndex = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;
                        float height = args.Dequeue().Value * 0.01f;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];
                        
                        if (camera == null)
                        {
                            if (args.Count > 0)
                            {
                                args.Dequeue();
                            }
                            break;
                        }

                        if (args.Count == 0)
                        {
                            Vector3 nodePos = path.GetWorldPosition(0);
                            nodePos.y = Utils.GroundHeightAtPoint(nodePos.x, nodePos.z) + height;
                            camera.transform.position = nodePos;
                            break;
                        }

                        int watchTarget = args.Dequeue().Value;
                        GameObject entity = fsmRunner.FSM.EntityTable[watchTarget].Object;
                        if (entity == null)
                        {
                            break;
                        }

                        camera.transform.LookAt(entity.transform, Vector3.up);
                        camera.SetTargetPath(path, targetSpeed, height);
                        
                        
                    }
                    break;
                case "camIsArrived":
                    {
                        if (CameraManager.Instance.IsMainCameraActive)
                        {
                            break;
                        }

                        var camera = CameraManager.Instance.ActiveCamera;
                        if (camera == null)
                        {
                            return 0;
                        }

                        if (camera.Arrived)
                        {
                            camera.Arrived = false;
                            return 1;
                        }
                        return 0;
                    }
                case "goto":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int pathIndex = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            car.SetTargetPath(path, targetSpeed);
                            break;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "isWithinNav":
                    {
                        int pathIndex = args.Dequeue().Value;
                        int entityIndex = args.Dequeue().Value;
                        int distance = args.Dequeue().Value;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];
                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                            
                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            bool within = car.IsWithinNav(path, distance);
                            return within ? 1 : 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "isWithinSqNav":
                    {
                        int pathIndex = args.Dequeue().Value;
                        int entityIndex = args.Dequeue().Value;
                        int distance = args.Dequeue().Value;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];
                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            bool within = car.IsWithinNav(path, (int)Mathf.Sqrt(distance));
                            return within ? 1 : 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "follow":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int targetIndex = args.Dequeue().Value;
                        int unk1 = args.Dequeue().Value;
                        int unk2 = args.Dequeue().Value;
                        int xOffset = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                        FSMEntity targetEntity = fsmRunner.FSM.EntityTable[targetIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        Car targetCar = targetEntity.Object.GetComponent<Car>();
                        if (car != null && targetCar != null)
                        {
                            car.SetFollowTarget(targetCar, xOffset, targetSpeed);
                            break;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "isAtFollow":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            bool atFollow = car.AtFollowTarget();
                            return atFollow ? 1 : 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "teleport":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int pathIndex = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;
                        int height = args.Dequeue().Value;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        Vector3 nodePos = path.GetWorldPosition(0);
                        nodePos.y = Utils.GroundHeightAtPoint(nodePos.x, nodePos.z) + height * 0.01f;
                        PlaceTeleportedEntity(entity, path, nodePos, targetSpeed, actionName, entityIndex, machine);
                    }
                    break;
                case "teleportOffset":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int pathIndex = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;
                        int height = args.Dequeue().Value;
                        var offsetX = args.Dequeue().Value;
                        var offsetZ = args.Dequeue().Value;

                        FSMPath path = fsmRunner.FSM.Paths[pathIndex];

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        Vector3 nodePos = path.GetWorldPosition(0) + new Vector3(offsetX, 0, offsetZ);
                        nodePos.y = Utils.GroundHeightAtPoint(nodePos.x, nodePos.z) + height * 0.01f;
                        PlaceTeleportedEntity(entity, path, nodePos, targetSpeed, actionName, entityIndex, machine);
                    }
                    break;
                case "isArrived":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity origoEntity = fsmRunner.FSM.EntityTable[entityIndex];
                        GameObject entity = origoEntity.Object;

                        Car car = entity.GetComponent<Car>();
                        if (car != null)
                        {
                            if (car.Arrived)
                            {
                                car.Arrived = false;
                                return 1;
                            }

                            return 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, origoEntity, machine);
                    }
                    break;
                case "sit":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            car.Sit();
                            break;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "setAvoid":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int avoidIndex = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                        FSMEntity avoidEntity = fsmRunner.FSM.EntityTable[avoidIndex];

                        Car car = entity.Object.GetComponent<Car>();
                        WorldEntity target = avoidEntity.WorldEntity;
                        if (car != null && target != null)
                        {
                            // TODO: Figure out 'avoid' logic - don't path near object?
                            break;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "setMaxAttackers":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int maxAttackers = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];

                        if (entity.WorldEntity != null)
                        {
                            entity.WorldEntity.MaxAttackers = maxAttackers;
                            break;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "setSkill":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int skill1 = args.Dequeue().Value;
                        int skill2 = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            car.Skill1 = skill1;
                            car.Skill2 = skill2;
                            return 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "setAgg":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int aggressionValue = args.Dequeue().Value;

                        FSMEntity entity = fsmRunner.FSM.EntityTable[entityIndex];
                        Car car = entity.Object.GetComponent<Car>();
                        if (car != null)
                        {
                            car.Aggressiveness = aggressionValue;
                            return 0;
                        }

                        LogUnhandledEntity(actionName, entityIndex, entity, machine);
                    }
                    break;
                case "isAttacked":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        if (car != null)
                        {
                            return car.ConsumeAttacked() ? 1 : 0;
                        }

                        return 0;
                    }
                case "isDead":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        if (entity != null && entity.WorldEntity != null)
                        {
                            return entity.WorldEntity.Alive ? 0 : 1;
                        }

                        return 0;
                    }
                case "isWithin":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int targetIndex = args.Dequeue().Value;
                        int distance = args.Dequeue().Value;

                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        FSMEntity target = GetEntity(fsmRunner, targetIndex);
                        if (entity == null || target == null || entity.Object == null || target.Object == null)
                        {
                            return 0;
                        }

                        bool within = Vector3.Distance(entity.Object.transform.position, target.Object.transform.position) < distance;
                        return within ? 1 : 0;
                    }
                case "cbFromPrior":
                    {
                        int soundId = args.Dequeue().Value;
                        int owner = args.Dequeue().Value;
                        int queueFlag = args.Dequeue().Value;
                        QueueRadio(fsmRunner, soundId, queueFlag, owner);
                    }
                    break;
                case "cbPrior":
                    {
                        int soundId = args.Dequeue().Value;
                        int queueFlag = args.Dequeue().Value;
                        QueueRadio(fsmRunner, soundId, queueFlag, -1);
                    }
                    break;
                case "rand":
                    {
                        IntRef arg = args.Dequeue();
                        IntRef val = args.Dequeue();
                        arg.Value = UnityEngine.Random.Range(0, val.Value);
                    }
                    break;
                case "stopCB":
                    RadioManager.Instance.Stop();
                    break;
                case "isCBEmpty":
                    {
                        return RadioManager.Instance.IsQueueEmpty() ? 1 : 0;
                    }
                case "startTimer":
                    int timerIndex = args.Dequeue().Value;
                    fsmRunner.Timers[timerIndex] = Time.time;
                    break;
                case "reveal":
                    MissionObjectives.Reveal(args.Dequeue().Value);
                    break;
                case "success":
                    MissionObjectives.Succeed(args.Dequeue().Value);
                    break;
                case "fail":
                    MissionObjectives.Fail(args.Dequeue().Value);
                    break;
                case "successAll":
                    MissionObjectives.SuccessAll(args.Dequeue().Value);
                    break;
                case "failAll":
                    MissionObjectives.FailAll(args.Dequeue().Value, 0);
                    break;
                case "failAllObj":
                    {
                        int delay = args.Dequeue().Value;
                        int failureNumber = args.Count > 0 ? args.Dequeue().Value : 0;
                        MissionObjectives.FailAll(delay, failureNumber);
                    }
                    break;
                case "cb":
                    QueueRadio(fsmRunner, args.Dequeue().Value, 3, -1);
                    break;
                case "killCB":
                    RadioManager.Instance.Clear();
                    break;
                case "nearestEnemy":
                    {
                        int entityIndex = args.Dequeue().Value;
                        IntRef output = args.Dequeue();
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        output.Value = FindNearestEnemy(fsmRunner, car);
                    }
                    break;
                case "attack":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int targetIndex = args.Count > 0 ? args.Dequeue().Value : -1;
                        if (args.Count > 0)
                        {
                            args.Dequeue();
                        }

                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        FSMEntity target = GetEntity(fsmRunner, targetIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        if (car != null)
                        {
                            car.SetAttackTarget(target != null ? target.WorldEntity : null);
                        }
                    }
                    break;
                case "evade":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int pathIndex = args.Dequeue().Value;
                        int targetSpeed = args.Dequeue().Value;
                        if (args.Count > 0)
                        {
                            args.Dequeue();
                        }

                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        if (car != null && pathIndex >= 0 && pathIndex < fsmRunner.FSM.Paths.Length)
                        {
                            car.SetTargetPath(fsmRunner.FSM.Paths[pathIndex], targetSpeed);
                        }
                    }
                    break;
                case "whoAttacked":
                    {
                        int entityIndex = args.Dequeue().Value;
                        IntRef output = args.Dequeue();
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        output.Value = EnsureEntityIndex(fsmRunner, car != null ? car.LastAttacker : null);
                    }
                    break;
                case "isEqualId":
                    {
                        int leftIndex = args.Dequeue().Value;
                        int rightIndex = args.Dequeue().Value;
                        FSMEntity left = GetEntity(fsmRunner, leftIndex);
                        FSMEntity right = GetEntity(fsmRunner, rightIndex);
                        GameObject leftObject = left != null ? left.Object : null;
                        GameObject rightObject = right != null ? right.Object : null;
                        return leftObject == rightObject ? 1 : 0;
                    }
                case "isWithinEnemy":
                    {
                        int entityIndex = args.Dequeue().Value;
                        int distance = args.Dequeue().Value;
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        return IsWithinEnemy(entity, distance) ? 1 : 0;
                    }
                case "hpLesser":
                    {
                        int entityIndex = args.Dequeue().Value;
                        if (args.Count > 0)
                        {
                            args.Dequeue();
                        }

                        int threshold = args.Count > 0 ? args.Dequeue().Value : 0;
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        if (entity == null || entity.WorldEntity == null)
                        {
                            return 0;
                        }

                        return entity.WorldEntity.HealthPercent < threshold ? 1 : 0;
                    }
                case "isGroovesFault":
                    {
                        int entityIndex = args.Dequeue().Value;
                        FSMEntity entity = GetEntity(fsmRunner, entityIndex);
                        Car car = entity != null && entity.Object != null ? entity.Object.GetComponent<Car>() : null;
                        return car != null && car.GroovesFault ? 1 : 0;
                    }
                case "salvage":
                    {
                        int soundId = args.Count > 0 ? args.Dequeue().Value : -1;
                        if (fsmRunner.FSM != null && fsmRunner.FSM.SoundClipTable != null &&
                            soundId >= 0 && soundId < fsmRunner.FSM.SoundClipTable.Length)
                        {
                            SalvageInventory.AddScriptPart(fsmRunner.FSM.SoundClipTable[soundId]);
                        }
                    }
                    break;
                default:
                    Debug.LogWarning("FSM action not implemented: " + actionName + " @ " + (machine.IP-1));
                    break;
            }

            return 0;
        }

        private void QueueRadio(FSMRunner fsmRunner, int soundId, int queueFlag, int owner)
        {
            bool endOfQueue;
            if (queueFlag == 1)
            {
                endOfQueue = false;
            }
            else if (queueFlag == 3)
            {
                endOfQueue = true;
            }
            else
            {
                endOfQueue = true;
                Debug.Log("Unknown value in cbPrior: " + queueFlag);
            }

            string soundName = fsmRunner.FSM.SoundClipTable[soundId];
            RadioManager.Instance.QueueRadioMessage(soundName, endOfQueue, owner);
        }

        private static Quaternion FacingAlongRoad(Transform car, Vector3 nodePos)
        {
            Vector3 currentForward = car.forward;
            currentForward.y = 0f;
            if (currentForward.sqrMagnitude < 0.01f)
            {
                currentForward = Vector3.forward;
            }
            else
            {
                currentForward.Normalize();
            }

            Quaternion fallback = Quaternion.LookRotation(currentForward, Vector3.up);
            if (RoadManager.Instance == null)
            {
                return fallback;
            }

            // Path node order is only a placement marker. Short skip paths such as
            // btaurus run backward along the road, so face the road in the direction
            // the car was already traveling.
            global::System.Collections.Generic.List<Road> roads = RoadManager.Instance.GetRoadsAroundPoint(nodePos);
            float bestDistance = 40f;
            Vector3 bestDirection = currentForward;
            Vector2 point = new Vector2(nodePos.x, nodePos.z);
            for (int roadIndex = 0; roadIndex < roads.Count; roadIndex++)
            {
                Road road = roads[roadIndex];
                if (road.Segments == null || road.Segments.Length < 2)
                {
                    continue;
                }

                for (int i = 0; i < road.Segments.Length - 1; i++)
                {
                    Vector2 start = road.Segments[i];
                    Vector2 end = road.Segments[i + 1];
                    Vector2 segment = end - start;
                    float lengthSq = segment.sqrMagnitude;
                    if (lengthSq < 0.01f)
                    {
                        continue;
                    }

                    float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSq);
                    float distance = Vector2.Distance(point, start + segment * t);
                    if (distance >= bestDistance)
                    {
                        continue;
                    }

                    Vector3 direction = new Vector3(segment.x, 0f, segment.y).normalized;
                    if (Vector3.Dot(direction, currentForward) < 0f)
                    {
                        direction = -direction;
                    }

                    bestDistance = distance;
                    bestDirection = direction;
                }
            }

            return Quaternion.LookRotation(bestDirection, Vector3.up);
        }

        private void PlaceTeleportedEntity(FSMEntity entity, FSMPath path, Vector3 nodePos, int targetSpeed, string actionName, int entityIndex, StackMachine machine)
        {
            if (entity == null || entity.Object == null)
            {
                Debug.LogWarning("FSM action '" + actionName + "' missing entity " + entityIndex + " @ " + (machine.IP - 1));
                return;
            }

            Quaternion rotation = FacingAlongRoad(entity.Object.transform, nodePos);

            Car car = entity.Object.GetComponent<Car>();
            if (car != null)
            {
                car.TeleportTo(nodePos, rotation, targetSpeed);
                car.SetTargetPath(path, targetSpeed);
                return;
            }

            entity.Object.transform.SetPositionAndRotation(nodePos, rotation);
            LogUnhandledEntity(actionName, entityIndex, entity, machine);
        }

        private static FSMEntity GetEntity(FSMRunner fsmRunner, int entityIndex)
        {
            FSMEntity[] table = fsmRunner.FSM.EntityTable;
            if (entityIndex < 0 || entityIndex >= table.Length)
            {
                return null;
            }

            return table[entityIndex];
        }

        private static int FindNearestEnemy(FSMRunner fsmRunner, Car car)
        {
            if (car == null)
            {
                return fsmRunner.FSM.EntityTable.Length;
            }

            int team = car.TeamId & 7;
            Car best = null;
            float bestDistance = float.MaxValue;
            Vector3 origin = car.transform.position;

            foreach (Car other in EntityManager.Instance.Cars)
            {
                if (other == null || other == car || !other.Alive)
                {
                    continue;
                }

                int otherTeam = other.TeamId & 7;
                if (otherTeam == 0 || otherTeam == team)
                {
                    continue;
                }

                Vector3 offset = other.transform.position - origin;
                float distance = offset.x * offset.x + offset.z * offset.z;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = other;
                }
            }

            return EnsureEntityIndex(fsmRunner, best);
        }

        private static bool IsWithinEnemy(FSMEntity entity, int distance)
        {
            if (entity == null || entity.Object == null)
            {
                return false;
            }

            Car car = entity.Object.GetComponent<Car>();
            int team = car != null ? car.TeamId & 7 : 0;
            Vector3 origin = entity.Object.transform.position;
            float range = distance * distance;

            foreach (Car other in EntityManager.Instance.Cars)
            {
                if (other == null || !other.Alive)
                {
                    continue;
                }

                int otherTeam = other.TeamId & 7;
                if (otherTeam == 0 || otherTeam == team)
                {
                    continue;
                }

                Vector3 offset = other.transform.position - origin;
                if (offset.x * offset.x + offset.z * offset.z < range)
                {
                    return true;
                }
            }

            return false;
        }

        private static int EnsureEntityIndex(FSMRunner fsmRunner, WorldEntity entity)
        {
            FSM fsm = fsmRunner.FSM;
            if (entity == null)
            {
                return fsm.EntityTable.Length;
            }

            for (int i = 0; i < fsm.EntityTable.Length; ++i)
            {
                FSMEntity slot = fsm.EntityTable[i];
                if (slot.WorldEntity == entity || slot.Object == entity.gameObject)
                {
                    return i;
                }
            }

            int index = fsm.EntityTable.Length;
            FSMEntity[] grown = new FSMEntity[index + 1];
            Array.Copy(fsm.EntityTable, grown, index);
            grown[index] = new FSMEntity
            {
                Label = entity.name,
                Value = entity.name,
                Id = entity.Id,
                Object = entity.gameObject,
                WorldEntity = entity
            };
            fsm.EntityTable = grown;
            entity.Id = index;
            return index;
        }
    }
}
