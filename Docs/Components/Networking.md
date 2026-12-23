# Networking

`GameServer` and `ServerRunner` on the host, `GameClient`, `ClientClock`, `ClientPrediction`, `FrameBuffer` and `ServerTimeline` on the client, and the codecs between them carry the fight over UDP. Every datagram is one `ClientPacket` or `ServerPacket` of `combat.proto`.

## Joining

A `JoinRequest` without a valid token is answered with a `Challenge`, whose token is a keyed hash of the sender's address. Only a client that receives at the address it claims can return it, and the host remembers nothing until then, so forged requests cost it no memory and send no traffic worth mentioning to a victim. The accepted player gets a random session number that has to be in every later packet. Discovery requests are padded to the length of their answer for the same reason.

## Snapshots

Every second tick the host captures a `WorldFrame`, in which each entity is an array of integers, and sends each player the difference to the last frame that player confirmed: a 64-bit mask of changed fields and one signed variable length integer for each. A player without a usable confirmed frame, such as a new one, gets the difference to nothing. The private fields of a fighter (stamina, cooldowns, buffered input) only go to its owner. A packet longer than 1200 bytes is split into fragments, since longer datagrams would be split by the network and lost as a whole more often.

Projectiles, zones and orbs are described by where and when they started, so they cost nothing while they fly.

## Inputs and the client's clock

The client runs ahead of the host by just enough that its input for a tick arrives shortly before the host simulates that tick. The host reports in every snapshot how early the newest input came, and `ClientClock` runs slightly faster or slower to hold that lead. Each packet repeats all inputs not yet simulated, up to 16, in columns of differences, so single losses go unnoticed. If an input is still missing in time, the host goes on with the last one.

## Prediction and correction

`ClientPrediction` keeps the integers it predicted for every tick. When the host's integers for a tick are the same, nothing happens. Otherwise it takes the host's state, repeats the later inputs, and lets the visible difference fade within a fraction of a second. A difference of more than 4 meters is a respawn or teleport and is shown at once.

## The time others are shown at

`ServerTimeline` shows the others a few ticks behind the newest snapshot. The delay grows with the measured jitter and is reported to the host, which rewinds victims by as much when it checks a melee hit. Events are held back until the shown time reaches them, so that a hit appears together with the body it strikes. The player's own shots start in the time of the own fighter and glide into the time of the others along their way.

## Ending

Both ends say goodbye with a few repeated packets, and give up on a silent other end after 6 seconds. Malformed packets, wrong sessions and impossible values are dropped or cut to their limits without an answer.
