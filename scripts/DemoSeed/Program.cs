using Microsoft.AspNetCore.Identity;
using Npgsql;

const string Conn =
    "Host=localhost;Port=5453;Database=sneget_pms;Username=pms;Password=pms";
const string Password = "Demo123!";
var adminId = Guid.Parse("11111111-1111-1111-1111-111111111101");
var hasher = new PasswordHasher<string>();
var hash = hasher.HashPassword("demo", Password);
var rng = new Random(20260824);

var depts = new (string Code, string Name)[]
{
    ("OIP", "Отдел инвестиционных проектов"),
    ("OGT", "ОГТ (технологи)"),
    ("CAST", "Литейный цех"),
    ("PRESS", "Прессовый участок"),
    ("ASSY", "Сборочный участок"),
    ("GALV", "Гальванический цех"),
    ("PDO", "Производственно-диспетчерский отдел"),
};

var users = new (string Login, string Name, string Dept, string Role)[]
{
    ("demo.user01", "Сотрудник01", "OIP", "DepartmentHead"),
    ("demo.user02", "Сотрудник02", "OIP", "Specialist"),
    ("demo.user03", "Сотрудник03", "OGT", "DepartmentHead"),
    ("demo.user04", "Сотрудник04", "OGT", "Specialist"),
    ("demo.user05", "Сотрудник05", "OGT", "Specialist"),
    ("demo.user06", "Сотрудник06", "OGT", "Specialist"),
    ("demo.user07", "Сотрудник07", "OGT", "Specialist"),
    ("demo.user08", "Сотрудник08", "OGT", "Specialist"),
    ("demo.user09", "Сотрудник09", "OGT", "Specialist"),
    ("demo.user10", "Сотрудник10", "OGT", "Specialist"),
    ("demo.user11", "Сотрудник11", "OGT", "Specialist"),
    ("demo.user12", "Сотрудник12", "OGT", "Specialist"),
    ("demo.user13", "Сотрудник13", "CAST", "DepartmentHead"),
    ("demo.user14", "Сотрудник14", "CAST", "Specialist"),
    ("demo.user15", "Сотрудник15", "CAST", "Specialist"),
    ("demo.user16", "Сотрудник16", "PRESS", "DepartmentHead"),
    ("demo.user17", "Сотрудник17", "PRESS", "Specialist"),
    ("demo.user18", "Сотрудник18", "ASSY", "DepartmentHead"),
    ("demo.master.assy", "Мастер сборочного участка", "ASSY", "Specialist"),
    ("demo.uchet.assy", "Учетчик сборочного участка", "ASSY", "Specialist"),
    ("demo.assembler", "Сборщик радиодеталей", "ASSY", "Specialist"),
    ("demo.user19", "Сотрудник19", "GALV", "DepartmentHead"),
    ("demo.user20", "Сотрудник20", "GALV", "Specialist"),
    ("demo.user21", "Сотрудник21", "GALV", "Specialist"),
    ("demo.user22", "Сотрудник22", "PDO", "DepartmentHead"),
};

var dueShop = new DateTimeOffset(2026, 7, 31, 15, 0, 0, TimeSpan.Zero);
var dueOip = new DateTimeOffset(2026, 8, 9, 15, 0, 0, TimeSpan.Zero);

var tasks = new List<(string Dept, string Login, string Title, string Purpose, DateTimeOffset Due)>();
void T(string d, string u, string title, string purpose, DateTimeOffset due) =>
    tasks.Add((d, u, title, purpose, due));

T("OIP", "demo.user01", "Руководство работой отдела", "Рассмотрение возникающих вопросов, организационно-контрольная работа ОИП.", dueOip);
T("OIP", "demo.user01", "Еженедельный план-график и отчет", "Составление еженедельного плана-графика работ и подготовка отчета за предшествующий период.", dueOip);
T("OIP", "demo.user01", "Распределение работ между сотрудниками", "Организационно-контрольная работа: распределение работ внутри отдела инвестиционных проектов.", dueOip);
T("OIP", "demo.user01", "Сбор сводных данных ОТиЗ по субсидии ПП1252", "Организация сбора сводных данных от ОТиЗ по субсидии, приложение 1.2, рабочая группа и АУП проекта.", dueOip);
T("OIP", "demo.user01", "Сбор отчетных данных КТО по субсидии ПП1252", "Организация сбора отчетных данных отдела КТО по субсидии, приложение 1.2.", dueOip);
T("OIP", "demo.user01", "Консолидация и сверка сводной формы ПП1252", "Консолидация и анализ информации на достоверность, сверка итогов и контрольных меток в сводной отчетной форме ПП1252.", dueOip);
T("OIP", "demo.user01", "Работа по отчетной документации субсидии", "Подготовка и сопровождение отчетной документации по субсидии.", dueOip);
T("OIP", "demo.user01", "Мониторинг проекта 392-ПП", "Созвон с исполнителями Департамента по проекту 392-ПП, обновление данных по текущей стадии.", dueOip);
T("OIP", "demo.user01", "Проект обратного инжиниринга для АПК", "Рассмотрение обращения АНО «Агентство по технологическому развитию» о реинжиниринге оборудования для предприятий АПК.", dueOip);
T("OIP", "demo.user01", "Мониторинг проекта ОЭЗ «Технополис Москва»", "Созвон с исполнителями Департамента, обновление данных по текущей стадии проекта.", dueOip);
T("OIP", "demo.user01", "Изучение мер поддержки", "Изучение мер поддержки по направлению деятельности отдела.", dueOip);
T("OIP", "demo.user01", "Должностная инструкция начальника ОИП", "Разработка должностной инструкции начальника отдела инвестиционных проектов.", dueOip);
T("OIP", "demo.user01", "Должностная инструкция сотрудника ОИП", "Разработка должностной инструкции сотрудника отдела инвестиционных проектов.", dueOip);
T("OIP", "demo.user01", "Проработка постановлений и программ", "Проработка постановлений, программ и решений правительства/министерств по вопросам сферы деятельности отдела.", dueOip);
T("OIP", "demo.user02", "Распределение ЗП по субсидии ПП1252", "Работа с файлами для распределения зарплаты по субсидии, приложение 1.2, рабочая группа и АУП.", dueOip);
T("OIP", "demo.user02", "Внесение сумм ЗП в платежные поручения", "Написание сумм зарплаты в платежные поручения по рабочей группе и АУП проекта ПП1252.", dueOip);
T("OIP", "demo.user02", "Сканирование ПП в папку субсидий", "Сканирование платежных поручений в папку субсидий с оттиском по рабочей группе и АУП.", dueOip);
T("OIP", "demo.user02", "Проверка приказов и простановка оттиска", "Получение, проверка, простановка оттиска на приказы по сотрудникам рабочей группы и АУП проекта ПП1252.", dueOip);
T("OIP", "demo.user02", "Консолидация затрат ЗП по ПП1252", "Заполнение рабочего файла по консолидации затрат зарплаты по рабочей группе и АУП.", dueOip);
T("OIP", "demo.user02", "Запросы плана/факта работ КТО", "Направление запросов на предоставление плана, факта и работ КТО по проекту ПП1252.", dueOip);

T("OGT", "demo.user03", "Распределение работ по ОГТ", "Распределение работ по отделу главного технолога.", dueShop);
T("OGT", "demo.user03", "Контроль выполнения работ по ОГТ", "Контроль выполнения работ по ОГТ за неделю.", dueShop);
T("OGT", "demo.user03", "Недельный план работ ОГТ", "Подготовка недельного плана работ ОГТ.", dueShop);
T("OGT", "demo.user03", "Отчет по недельному плану ОГТ", "Подготовка отчета по недельному плану работ ОГТ.", dueShop);
T("OGT", "demo.user03", "Подбор кодов ОКПД2 в ERP", "Подбор кодов ОКПД2 и внесение в ERP по запросу.", dueShop);
T("OGT", "demo.user03", "Работа с должностными инструкциями", "Актуализация должностных инструкций ОГТ.", dueShop);
T("OGT", "demo.user03", "Данные для сертификации СТ-1", "Подготовка данных для сертификации СТ-1, корректировки по необходимости.", dueShop);
T("OGT", "demo.user03", "Проверка вновь разработанных ТД", "Проверка вновь разработанных технологических документов и корректировок по замечаниям.", dueShop);
T("OGT", "demo.user03", "Корректировка СТО СМК-II-19", "Ознакомление с корректировкой СТО СМК-II-19, направление замечаний и предложений.", dueShop);
T("OGT", "demo.user03", "Проекты решений с КБП (Тула)", "Подготовка проектов решений: длина лужения 2+2; нарушение гальванического покрытия под лаком.", dueShop);
T("OGT", "demo.user04", "Разделительное покрытие Политрен Э-615/0", "Ознакомление и заказ разделительного покрытия для пресс-форм Политрен Э-615/0.", dueShop);
T("OGT", "demo.user04", "Согласование ТП штифт ВЖАЯ.713311.015", "Согласование технологического процесса механической обработки штифта.", dueShop);
T("OGT", "demo.user04", "Поиск эмали для СНП336/СНП337", "Поиск эмали для корпусных деталей СНП336, СНП337.", dueShop);
T("OGT", "demo.user04", "Контроль химсостава алюминиевых сплавов", "Контроль и корректировка химического состава алюминиевых сплавов.", dueShop);
T("OGT", "demo.user04", "Акт исследования РП14А-21Г6 2306", "Помощь в составлении акта исследования выхода из строя соединителя.", dueShop);
T("OGT", "demo.user04", "Инструмент для фаски СНП336/337", "Подбор инструмента для устранения некачественной фаски на резьбовых отверстиях М2,5.", dueShop);
T("OGT", "demo.user04", "Обучение работе на спектрометре", "Обучение нового сотрудника службы метрологии работе на спектрометре.", dueShop);
T("OGT", "demo.user04", "КП на литейные пресс-формы СНП336/337", "Предоставление информации для разработки КП изготовления литейных пресс-форм.", dueShop);
T("OGT", "demo.user05", "Работа в 1С ERP по заявке ПЭО", "Ведение работ в 1С ERP по заявке ПЭО.", dueShop);
T("OGT", "demo.user05", "ТП хим. покрытия СНЦ144С", "Работа над ТП для хим. покрытия хаки СНЦ144С (внесено около 50% объема).", dueShop);
T("OGT", "demo.user05", "Этикетки для гальванических ванн", "Разработка этикеток для гальванических ванн.", dueShop);
T("OGT", "demo.user05", "Расчет стороннего заказа", "Расчет стороннего заказа.", dueShop);
T("OGT", "demo.user06", "Ознакомление с СТО СМК", "Ознакомление с СТО СМК предприятия.", dueShop);
T("OGT", "demo.user06", "Ознакомление с гальваническим цехом", "Ознакомление с работой гальванического цеха.", dueShop);
T("OGT", "demo.user06", "Совместное проведение КТД", "Совместное проведение КТД с сотрудником №5", dueShop);
T("OGT", "demo.user06", "Методика нормирования гальванопокрытий", "Ознакомление с методикой нормирования при нанесении гальванического покрытия.", dueShop);
T("OGT", "demo.user06", "Набор контактов ГРПМШ-1", "Набор контактов на сборочном участке ГРПМШ-1.", dueShop);
T("OGT", "demo.user06", "Ознакомление с 1С ERP", "Ознакомление с 1С ERP, расчет стороннего заказа с сотрудником №5", dueShop);
T("OGT", "demo.user07", "Корректировка инструмента ТП гнезд СНЦ144С", "Корректировка инструмента в ТП ВЖАЯ.02341.00507 (гнезда СНЦ144С).", dueShop);
T("OGT", "demo.user07", "Заполнение ресурсных спецификаций", "Заполнение ресурсных спецификаций по запросу.", dueShop);
T("OGT", "demo.user08", "Корректировка ТП ВЖАЯ.02341.00508", "Корректировка по режущему инструменту и согласование ТП корпусов СНЦ144С.", dueShop);
T("OGT", "demo.user09", "Замечания ТД литья пластмассы СНЦ144С", "Исправление замечаний в ТД на групповой техпроцесс литья изолятора СНЦ144С.", dueShop);
T("OGT", "demo.user09", "Средства контроля изолятора", "Разработка средств технического контроля (контур) деталей «изолятор».", dueShop);
T("OGT", "demo.user09", "Замечания ТД литья резины СНЦ144С", "Исправление замечаний в ТД на групповой техпроцесс литья деталей из резины СНЦ144С.", dueShop);
T("OGT", "demo.user10", "ТД сборки колец уплотнительных УКСЖ", "Корректировка и согласование ТД сборки колец уплотнительных УКСЖ.", dueShop);
T("OGT", "demo.user10", "Испытания уплотнительных колец", "Испытания уплотнительных колец на относительную остаточную деформацию при постоянном сжатии.", dueShop);
T("OGT", "demo.user10", "ТП деталей из резины СНЦ179", "Написание технологического процесса изготовления деталей из резины изделий СНЦ179.", dueShop);
T("OGT", "demo.user10", "Пескоструй колодки 3ОФ95", "Пескоструйная обработка колодки 3ОФ95 с сохранением высоты лужения, 614 шт.", dueShop);
T("OGT", "demo.user10", "3D-печать кассет для пескоструя", "3D-печать кассет для пескоструйной обработки колодок.", dueShop);
T("OGT", "demo.user11", "КТД сборочного участка и мехцеха", "Контроль технологической дисциплины сборочного участка и механического цеха.", dueShop);
T("OGT", "demo.user11", "ТП сборки коробки тип 1-3", "Разработка технологического процесса сборки коробки тип 1-3.", dueShop);
T("OGT", "demo.user11", "Карты обмеров изоляторов СНЦ144С", "Разработка карт обмеров на изоляторы уплотняющие СНЦ144С (2 шт.).", dueShop);
T("OGT", "demo.user11", "Редактирование карт обмеров РП14А", "Редактирование карт обмеров РП14А.", dueShop);
T("OGT", "demo.user11", "Карты обмеров БРС/СНЦ179/СНЦ144С", "Разработка карт обмеров: БРС 2 шт., СНЦ179 2 шт., СНЦ144С 10 шт.", dueShop);
T("OGT", "demo.user12", "Изменения ВЖАЯ.72-2026ИИ в копии МПК", "Внесение изменений по извещению в учтенные копии перечня МПК для БРС.", dueShop);
T("OGT", "demo.user12", "Выдача учтенных копий КД СНЦ144С", "Регистрация и выдача учтенных копий КД кожухов и сборок СНЦ144С в ОТК, ВП, ОГК.", dueShop);

T("CAST", "demo.user13", "Задание участку литья", "Формирование задания для участка литья на основании плана производства.", dueShop);
T("CAST", "demo.user13", "Задание участку мехобработки корпусов", "Формирование задания для участка механической обработки корпусов.", dueShop);
T("CAST", "demo.user13", "Задание участку лакокраски", "Формирование задания для участка лакокраски.", dueShop);
T("CAST", "demo.user13", "Задание участку галтовки", "Формирование задания для участка галтовки.", dueShop);
T("CAST", "demo.user14", "Заявки на покупку ТМЦ", "Составление заявок на покупку ТМЦ для литейного цеха.", dueShop);
T("CAST", "demo.user15", "Сопровождение выпуска продукции", "Проведение выпущенной продукции литейного цеха.", dueShop);
T("CAST", "demo.user13", "Заявки на ЗИП литейных форм", "Составление заявок на приобретение и изготовление ЗИП для ремонта литейных форм.", dueShop);
T("CAST", "demo.user13", "Контроль технологической дисциплины", "Контроль технологической дисциплины на участках литейного цеха.", dueShop);
T("CAST", "demo.user13", "Анализ дефектов отливок", "Анализ дефектов отливок.", dueShop);
T("CAST", "demo.user13", "Ведение текущей документации литейного цеха", "Ведение текущей документации литейного цеха.", dueShop);
T("CAST", "demo.user13", "Решение проблем на участках литейного цеха", "Участие в решении возникающих проблем на участках литейного цеха.", dueShop);

T("PRESS", "demo.user16", "Задание участку прессования", "Формирование задания для участка прессования на основании плана производства.", dueShop);
T("PRESS", "demo.user17", "Задание участку мехобработки изоляторов", "Формирование задания для участка механической обработки изоляторов.", dueShop);
T("PRESS", "demo.user16", "Подготовка форм к хромированию", "Формирование задания по ремонту форм и подготовке к хромированию.", dueShop);
T("PRESS", "demo.user16", "Заявки на ТМЦ прессового участка", "Составление заявок на покупку ТМЦ.", dueShop);
T("PRESS", "demo.user16", "Заявки на ЗИП пресс-форм", "Составление заявок на приобретение и изготовление ЗИП для ремонта пресс-форм.", dueShop);
T("PRESS", "demo.user16", "Испытания форм СНЦ144С/СНЦ179/БРС", "Испытания форм СНЦ144С, СНЦ179, БРС, освоение новых изделий.", dueShop);
T("PRESS", "demo.user16", "Анализ дефектов изоляторов", "Анализ дефектов изоляторов.", dueShop);
T("PRESS", "demo.user16", "Пооперационный контроль по техпроцессу", "Пооперационный контроль согласно техпроцессу.", dueShop);
T("PRESS", "demo.user17", "Ведение документации прессового участка", "Ведение текущей документации прессового участка.", dueShop);
T("PRESS", "demo.user16", "Проблемы с пресс-формами и оснасткой", "Участие в решении возникающих проблем с пресс-формами и приспособлениями.", dueShop);

T("ASSY", "demo.master.assy", "Запуск продукции по плану", "Осуществлять запуск продукции согласно плану. Серийная продукция.", dueShop);
T("ASSY", "demo.uchet.assy", "Выпуск продукции по плану", "Осуществлять выпуск продукции согласно плану.", dueShop);
T("ASSY", "demo.master.assy", "Контроль технологической дисциплины сборки", "Осуществление контроля технологической дисциплины на сборочном участке.", dueShop);
T("ASSY", "demo.assembler", "Сборка соединителей по ТП", "Сборка соединителей согласно действующим ТП в соответствии с планом производства.", dueShop);
T("ASSY", "demo.user18", "Вопросы качества продукции", "Решение вопросов по качеству продукции с привлечением ОТК и КТО.", dueShop);
T("ASSY", "demo.user18", "СНЦ144С ОКР: несоответствия ПСИ", "Участие в устранении несоответствий, выявленных при проведении ПСИ по СНЦ144С ОКР.", dueShop);

T("GALV", "demo.user19", "Сменное задание гальванического цеха", "Формирование сменного задания для гальванического цеха на основании плана производства.", dueShop);
T("GALV", "demo.user20", "План работ лаборатории на неделю", "Составление плана работ лаборатории гальванического цеха на неделю.", dueShop);
T("GALV", "demo.user21", "Задание водоподготовке и нейтрализации", "Формирование задания для участка водоподготовки и станции нейтрализации.", dueShop);
T("GALV", "demo.user19", "Заявки на ТМЦ гальванического цеха", "Составление заявок на покупку ТМЦ.", dueShop);
T("GALV", "demo.user21", "Обезвреживание гальванических стоков", "Обезвреживание гальванических стоков, контроль работы оборудования станции нейтрализации.", dueShop);
T("GALV", "demo.user20", "Анализ сточных вод", "Анализ сточных вод (при наборе в отстойник 10 м³ очищенной воды).", dueShop);
T("GALV", "demo.user20", "Анализ растворов и электролитов", "Ежедневный анализ растворов и электролитов.", dueShop);
T("GALV", "demo.user19", "Подготовка к замене электролита эматалирования", "Подготовка к замене электролита эматалирования.", dueShop);
T("GALV", "demo.user19", "Рассмотрение сторонних заявок", "Рассмотрение новых сторонних заказов.", dueShop);
T("GALV", "demo.user19", "Покрытие золото-серебро", "Покрытие деталей сплавом золото-серебро с подслоем меди и блестящего никеля.", dueShop);
T("GALV", "demo.user19", "Покрытие золото-никель", "Покрытие деталей сплавом золото-никель с подслоем меди и блестящего никеля.", dueShop);
T("GALV", "demo.user19", "Наставничество гальваников", "Контроль за деятельностью гальваников.", dueShop);
T("GALV", "demo.user19", "Контроль технологической дисциплины цеха", "Контроль технологической дисциплины в гальваническом цехе.", dueShop);
T("GALV", "demo.user19", "Анализ дефектов покрытий", "Анализ дефектов покрытий.", dueShop);
T("GALV", "demo.user19", "Пооперационный контроль гальваники", "Пооперационный контроль согласно техпроцессу.", dueShop);
T("GALV", "demo.user21", "Ведение документации гальванического цеха", "Ведение текущей документации гальванического цеха.", dueShop);
T("GALV", "demo.user19", "Проблемы гальванических ванн", "Участие в решении возникающих проблем в работе гальванических ванн.", dueShop);
T("GALV", "demo.user19", "Совещания гальванического цеха", "Участие в совещаниях.", dueShop);
T("GALV", "demo.user19", "Ежедневные отчеты по дефициту сборки", "Составление ежедневных отчетов по работе цеха с дефицитом сборочного участка.", dueShop);
T("GALV", "demo.user19", "Еженедельный план и отчет цеха", "Составление планов и отчетов о работе гальванического цеха.", dueShop);

T("PDO", "demo.user22", "Отчетность по дефицитным позициям", "Обновление отчетности по дефицитным позициям для каждого цеха и доведение информации до руководителей участков.", dueShop);
T("PDO", "demo.user22", "Ежедневный отчет по планам участков", "Ежедневный отчет по выполнению планов по участкам и цехам.", dueShop);
T("PDO", "demo.user22", "Справка по выпуску сборочного участка", "Формирование справки по выпуску продукции сборочным участком (ежедневно).", dueShop);
T("PDO", "demo.user22", "Заявка на покрытие комплектующих", "Формирование заявки на покрытие комплектующих, подготовка комплекта документов и упаковка посылки.", dueShop);
T("PDO", "demo.user22", "Корректировка планов после февральского выпуска", "Пересмотр складских запасов после выпуска февральского плана и корректировка планов участков.", dueShop);
T("PDO", "demo.user22", "План сборки на июнь", "Формирование плана производства для сборочного участка на июнь.", dueShop);
T("PDO", "demo.user22", "План прессового участка на июнь", "Формирование плана производства для прессового участка на июнь.", dueShop);
T("PDO", "demo.user22", "План механического цеха на июнь", "Формирование плана производства для механического цеха на июнь.", dueShop);
T("PDO", "demo.user22", "План литейного цеха на июнь", "Формирование плана производства для литейного цеха на июнь.", dueShop);
T("PDO", "demo.user22", "План гальванического цеха на июнь", "Формирование плана производства для гальванического цеха на июнь.", dueShop);
T("PDO", "demo.user22", "Пересмотр остатков и заявка на закупку", "Пересмотр остатков, при необходимости оформление заявки на закупку.", dueShop);

await using var conn = new NpgsqlConnection(Conn);
await conn.OpenAsync();
await using var tx = await conn.BeginTransactionAsync();

async Task Exec(string sql, params (string, object?)[] args)
{
    await using var cmd = new NpgsqlCommand(sql, conn, tx);
    foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
    await cmd.ExecuteNonQueryAsync();
}

await Exec("""
    DELETE FROM work_events WHERE "ActorUserId" IN (SELECT "Id" FROM users WHERE "Login" LIKE 'demo.%');
    DELETE FROM effects WHERE "RecordedByUserId" IN (SELECT "Id" FROM users WHERE "Login" LIKE 'demo.%');
    DELETE FROM tasks WHERE "CreatedByUserId" IN (SELECT "Id" FROM users WHERE "Login" LIKE 'demo.%');
    DELETE FROM user_role_assignments WHERE "UserId" IN (SELECT "Id" FROM users WHERE "Login" LIKE 'demo.%');
    DELETE FROM user_departments WHERE "UserId" IN (SELECT "Id" FROM users WHERE "Login" LIKE 'demo.%');
    DELETE FROM users WHERE "Login" LIKE 'demo.%';
    DELETE FROM departments WHERE "Code" IN ('OIP','OGT','CAST','PRESS','ASSY','GALV','PDO');
    """);

var deptIds = new Dictionary<string, Guid>();
foreach (var d in depts)
{
    var id = Guid.NewGuid();
    deptIds[d.Code] = id;
    await Exec("""
        INSERT INTO departments ("Id","Code","Name","IsActive")
        VALUES (@id,@code,@name,TRUE);
        """,
        ("id", id), ("code", d.Code), ("name", d.Name));
}

var userIds = new Dictionary<string, Guid>();
foreach (var u in users)
{
    var id = Guid.NewGuid();
    userIds[u.Login] = id;
    await Exec("""
        INSERT INTO users ("Id","Login","DisplayName","Email","PasswordHash","IsActive","CreatedAt")
        VALUES (@id,@login,@name,@email,@hash,TRUE,@at);
        """,
        ("id", id), ("login", u.Login), ("name", u.Name + " [демо]"),
        ("email", u.Login + "@example.local"), ("hash", hash),
        ("at", new DateTimeOffset(2026, 7, 27, 6, 0, 0, TimeSpan.Zero)));
    await Exec("""
        INSERT INTO user_departments ("UserId","DepartmentId","IsPrimary","IsActive")
        VALUES (@u,@d,TRUE,TRUE);
        """,
        ("u", id), ("d", deptIds[u.Dept]));
    await Exec("""
        INSERT INTO user_role_assignments
        ("Id","UserId","Role","ScopeDepartmentId","Basis","GrantedByUserId","GrantedAt","ValidFrom","ValidTo","RevokedAt")
        VALUES (@id,@u,@role,@d,'Демо-данные для показа MVP',@admin,@at,@from,NULL,NULL);
        """,
        ("id", Guid.NewGuid()), ("u", id), ("role", u.Role), ("d", deptIds[u.Dept]),
        ("admin", adminId),
        ("at", new DateTimeOffset(2026, 7, 27, 6, 0, 0, TimeSpan.Zero)),
        ("from", new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero)));
}

string Status()
{
    var roll = rng.Next(100);
    return roll switch
    {
        < 42 => "Done",
        < 68 => "Doing",
        < 82 => "Review",
        < 93 => "Backlog",
        _ => "Blocked"
    };
}
string Priority()
{
    var roll = rng.Next(100);
    return roll switch
    {
        < 8 => "P1",
        < 28 => "P2",
        < 82 => "P3",
        _ => "P4"
    };
}
static string Trunc(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

var done = 0;
foreach (var t in tasks)
{
    var id = Guid.NewGuid();
    var userId = userIds[t.Login];
    var deptId = deptIds[t.Dept];
    var status = Status();
    var priority = Priority();
    var createdAt = new DateTimeOffset(2026, 7, 27, 6 + rng.Next(10), rng.Next(60), 0, TimeSpan.Zero);
    DateTimeOffset? completedAt = null;
    var overtime = false;
    if (status == "Done")
    {
        done++;
        completedAt = new DateTimeOffset(2026, 7, 27 + rng.Next(5), 14, 0, 0, TimeSpan.Zero);
        overtime = rng.Next(100) < 12;
    }

    await Exec("""
        INSERT INTO tasks
        ("Id","Title","Purpose","DoneCriteria","WorkType","Priority","Status","Source",
         "DepartmentId","ProjectId","ParentTaskId","AssigneeId","RequesterUserId","CreatedByUserId",
         "CreatedAt","DueAt","CompletedAt","CompletedOvertime","NeedsManagementDecision","ReviewComment")
        VALUES
        (@id,@title,@purpose,@crit,'Operational',@prio,@status,'HeadCreated',
         @dept,NULL,NULL,@assignee,@admin,@assignee,
         @created,@due,@completed,@ot,FALSE,NULL);
        """,
        ("id", id), ("title", Trunc(t.Title, 300)), ("purpose", Trunc(t.Purpose, 4000)),
        ("crit", Trunc("Работа выполнена: " + t.Title, 4000)),
        ("prio", priority), ("status", status), ("dept", deptId),
        ("assignee", userId), ("admin", adminId),
        ("created", createdAt), ("due", t.Due),
        ("completed", completedAt), ("ot", overtime));

    await Exec("""
        INSERT INTO work_events ("Id","TaskId","EventType","Summary","PayloadJson","ActorUserId","OccurredAt")
        VALUES (@id,@task,'Created','Создана задача (HeadCreated)',NULL,@actor,@at);
        """,
        ("id", Guid.NewGuid()), ("task", id), ("actor", userId), ("at", createdAt));
    await Exec("""
        INSERT INTO work_events ("Id","TaskId","EventType","Summary","PayloadJson","ActorUserId","OccurredAt")
        VALUES (@id,@task,'Assigned',@sum,NULL,@actor,@at);
        """,
        ("id", Guid.NewGuid()), ("task", id), ("sum", "Назначен " + t.Login),
        ("actor", userId), ("at", createdAt));

    if (status == "Done" && completedAt is not null)
    {
        await Exec("""
            INSERT INTO work_events ("Id","TaskId","EventType","Summary","PayloadJson","ActorUserId","OccurredAt")
            VALUES (@id,@task,'Done','Закрыта по итогам недели',NULL,@actor,@at);
            """,
            ("id", Guid.NewGuid()), ("task", id), ("actor", userId), ("at", completedAt));
        await Exec("""
            INSERT INTO effects ("Id","TaskId","Summary","RecordedAt","RecordedByUserId")
            VALUES (@id,@task,@sum,@at,@actor);
            """,
            ("id", Guid.NewGuid()), ("task", id),
            ("sum", Trunc("Выполнено: " + t.Title, 4000)),
            ("at", completedAt), ("actor", userId));
    }
}

await tx.CommitAsync();
Console.WriteLine($"OK depts={depts.Length} users={users.Length} tasks={tasks.Count} done={done}");
Console.WriteLine($"password={Password}");
