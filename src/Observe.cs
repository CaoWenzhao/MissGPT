using System;
using System.Windows;
namespace Lilac
{
    internal sealed partial class Stage
    {
        Point lastSeen, focusPoint;
        double eyeTracking, watchTurn;
        double lastMoveAt = -10, lastSeenAt = -10, focusStart = -10, interest, lookCloser, focusSide, returning, awayAt = -10;
        bool attending, awaitReturn, lostSight;
        bool changingGaze
        {
            get
            {
                return (attending && now - focusStart < 4.45) || (!attending && interest > .01)
            || now - lastMoveAt < .33 || (lostSight && now - lastSeenAt < .85) || (eyeTracking > .01 && eyeTracking < .985) || returning > .004 || art.Settling;
            }
        }
        Point Observe(Point cursor, double dt)
        {
            bool ready = Frame == Beat.Watch && !UsingSpace && !petting && !InCostume;
            bool nearHead = Near && !OverGrip(cursor) && (cursor - EyeCenter).Length < 394;
            // Hold the last visible point for a fraction of a second on departure,
            // then follow the retreating cursor. Do not freeze when it is nearby.
            if (!ready)
                lastSeenAt = -10;
            else if (nearHead)
            {
                if ((lastSeen - cursor).Length > 4 || lastSeenAt < 0)
                    lastMoveAt = now;
                lastSeenAt = now;
                lastSeen = cursor;
            }
            lostSight = ready && !nearHead;
            bool still = ready && nearHead && edge < .025;
            if (still)
            {
                if (!attending || (cursor - focusPoint).Length > 44)
                {
                    focusStart = now;
                    focusPoint = cursor;
                }
                double side = Ink.Clamp((focusPoint.X - AX - centerShift) / 150, -1, 1);
                side -= .255 * Ease(1 - Math.Abs(side) / .58);
                focusSide = EaseTo(focusSide, side, 8, dt);
            }
            // A moving hand leads the head. Keep the head's small turn separate
            // from the longer curious tilt when the cursor finally comes to rest.
            double pan = still ? Ink.Clamp((cursor.X - AX - centerShift) / 227, -1, 1) : 0;
            watchTurn = EaseTo(watchTurn, pan, still ? 5.7 : 8, dt);
            bool continuous = ready && (Air.Returning || nearHead || now - lastSeenAt < .51) || Frame == Beat.Soft || Frame == Beat.Horn || habit.Active;
            eyeTracking = EaseTo(eyeTracking, continuous ? 1 : 0, continuous ? 25 : 8.4, dt);
            if (eyeTracking < .001)
                eyeTracking = 0;
            if (eyeTracking > .997)
                eyeTracking = 1;
            art.FollowHand = Ease((eyeTracking - .02) / .96);
            attending = still;
            double dwell = still ? now - focusStart : 0;
            interest = EaseTo(interest, Ease((dwell - .38) / .62) * (1 - Ease((dwell - 3.11) / 1.06)), 9.7, dt);
            lookCloser = EaseTo(lookCloser, Ease((dwell - 1.05) / .73) * (1 - Ease((dwell - 2.73) / 1.12)), 10, dt);
            if (petting)
            {
                awaitReturn = !touchedCurl && !touchedHorn;
                awayAt = -10;
            }
            else if (UsingSpace || now - lastUp > 2.7)
                awaitReturn = false;
            else if (awaitReturn)
            {
                if ((cursor - EyeCenter).Length > 440 && awayAt < 0)
                    awayAt = now;
                if (nearHead && awayAt > 0 && now - awayAt > .12)
                {
                    returning = 1;
                    awaitReturn = false;
                }
            }
            returning = EaseTo(returning, 0, 3.7, dt);
            if (ready && !nearHead && now - lastSeenAt < .23)
                return lastSeen;
            return cursor;
        }
    }
}
