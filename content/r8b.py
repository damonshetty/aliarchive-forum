import sys
from r8 import tile
from aa_post import *
W="https://en.wikipedia.org/wiki/Muhammad_Ali"
raw=f"""## Muhammad Ali outside the ring: a timeline

Ali's life outside boxing, as recorded in [Wikipedia's Muhammad Ali article]({W}). For his fights, see the [Fight Record Explorer]({U('explorer')}) and the [Fight Hub](/t/40).

| Year | What happened |
|---|---|
| **1942** | Born Cassius Marcellus Clay Jr. on January 17 in Louisville, Kentucky. |
| **1954** | Starts training as an amateur boxer at age 12. |
| **1960** | Wins Olympic light-heavyweight gold in Rome at 18. |
| **1963** | Releases the spoken-word album *I Am the Greatest!*, which is nominated for a Grammy. |
| **1964** | Soon after beating Liston, takes the name Cassius X and then Muhammad Ali, after joining the Nation of Islam. Marries Sonji Roi; they divorce in January 1966. |
| **1967** | April 28: refuses induction into the U.S. Armed Forces in Houston. June 20: convicted of violating Selective Service laws. August 17: marries Belinda Boyd. See [The Exile]({U('exile')}). |
| **1969** | Appears in the short-lived Broadway musical *Buck White*. |
| **1971** | June 28: the Supreme Court overturns his conviction 8–0 in *Clay v. United States*. |
| **1972** | Makes the Hajj pilgrimage to Mecca. |
| **mid-1970s** | Moves to Sunni Islam after the death of Nation of Islam leader Elijah Muhammad. |
| **1975** | Publishes his autobiography *The Greatest: My Own Story*, written with Richard Durham. |
| **1976** | Releases *The Adventures of Ali and His Gang vs. Mr. Tooth Decay*, also Grammy-nominated. |
| **1977** | Plays himself in the film *The Greatest*. Marries Veronica Porché. Daughter Laila, later a professional boxer, is born in December. |
| **1978** | Stars as Gideon Jackson in the TV film *Freedom Road*. |
| **1981** | Retires from boxing and focuses on religion, philanthropy and activism. |
| **1984** | Makes public his diagnosis of Parkinson's syndrome. |
| **1986** | November 19: marries Yolanda "Lonnie" Williams. |
| **1990** | Travels to Iraq before the Gulf War and secures the release of American hostages. |
| **1996** | Lights the flame at the Atlanta Olympics and receives a replacement gold medal. |
| **1997** | Receives the Arthur Ashe Courage Award. |
| **1999** | Named Sportsman of the Century by *Sports Illustrated* and Sports Personality of the Century by the BBC. |
| **2001** | Receives the Presidential Citizens Medal from President Bill Clinton (January). |
| **2002** | Receives a star on the Hollywood Walk of Fame, the only one mounted on a wall. Visits Kabul as a UN Messenger of Peace (November). |
| **2005** | Opens the Muhammad Ali Center in Louisville with Lonnie (November). Receives the Presidential Medal of Freedom from President George W. Bush (November), and the Otto Hahn Peace Medal in Gold in Berlin (December). |
| **2009** | Visits Ennis, County Clare, Ireland, home of his great-grandfather Abe Grady. |
| **2016** | Dies on June 3 in Scottsdale, Arizona, aged 74. On June 10 a funeral procession passes through Louisville to Cave Hill Cemetery. |

**Sources:** Wikipedia, ["Muhammad Ali"]({W}), including the sections on early life, the Vietnam War and his draft refusal, personal life, later years and death. The quickest way to check a date is to search that page for it.

**Spot an error?** Reply with a source and we'll correct it.

**Explore more:** [Start Here](/t/72) · [On This Day]({U('onthisday')}) · [Quizzes]({U('quizhub')})"""
topic('lifetimeline',"Muhammad Ali outside the ring: a life timeline, 1942–2016",tile('life','OUTSIDE THE RING','1942','A LIFE TIMELINE · 1942–2016')+raw,6)
print(U('lifetimeline'))
